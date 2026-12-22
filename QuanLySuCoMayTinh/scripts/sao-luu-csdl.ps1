# Sao lưu CSDL SQL Server trên máy và thử khôi phục sang một CSDL tạm.
# Chạy: pwsh scripts/sao-luu-csdl.ps1 [-MayChu 'KILLER\SQLEXPRESS'] [-CSDL QuanLySuCoMayTinh] [-GiuLai 14]
# Tệp .bak nằm ở thư mục sao lưu mặc định của SQL Server. Chỉ xóa bản cũ do chính script này tạo.
param([string]$MayChu='KILLER\SQLEXPRESS',[string]$CSDL='QuanLySuCoMayTinh',[int]$GiuLai=14,[switch]$KhongThuKhoiPhuc)
$ErrorActionPreference='Stop'
if($CSDL -notmatch '^\w+$'){throw 'Ten CSDL khong hop le'}
$cn=New-Object System.Data.SqlClient.SqlConnection "Server=$MayChu;Database=master;Integrated Security=True;TrustServerCertificate=True"
function Invoke-Sql($q){$c=$cn.CreateCommand();$c.CommandTimeout=300;$c.CommandText=$q;$t=New-Object Data.DataTable;$t.Load($c.ExecuteReader());,$t}
$cn.Open()
try{
 $dir=(Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400)) p").Rows[0].p
 $tep=Join-Path $dir "$($CSDL)_tudong_$(Get-Date -Format yyyyMMdd_HHmmss).bak"
 [void](Invoke-Sql "BACKUP DATABASE [$CSDL] TO DISK=N'$tep' WITH COPY_ONLY,CHECKSUM,INIT")
 [void](Invoke-Sql "RESTORE VERIFYONLY FROM DISK=N'$tep' WITH CHECKSUM")
 "Da sao luu va kiem tra: $tep"
 if(!$KhongThuKhoiPhuc){
  $tam="$($CSDL)_ThuKhoiPhuc_$(Get-Date -Format HHmmss)"
  if((Invoke-Sql "SELECT DB_ID('$tam') i").Rows[0].i -isnot [DBNull]){throw "Da co CSDL $tam"}
  $data=(Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400)) p").Rows[0].p
  $move=((Invoke-Sql "RESTORE FILELISTONLY FROM DISK=N'$tep'").Rows|ForEach-Object{"MOVE N'$($_.LogicalName)' TO N'$(Join-Path $data "$($tam)_$($_.FileId)")'"}) -join ','
  try{
   [void](Invoke-Sql "RESTORE DATABASE [$tam] FROM DISK=N'$tep' WITH $move")
   $dem="SELECT t.name,SUM(p.rows) n FROM [{0}].sys.tables t JOIN [{0}].sys.partitions p ON p.object_id=t.object_id AND p.index_id IN(0,1) GROUP BY t.name ORDER BY t.name"
   $a=(Invoke-Sql ($dem -f $CSDL)).Rows|ForEach-Object{"$($_.name)=$($_.n)"}; $b=(Invoke-Sql ($dem -f $tam)).Rows|ForEach-Object{"$($_.name)=$($_.n)"}
   if(Compare-Object $a $b){throw 'So dong sau khoi phuc khac CSDL goc'}
   "Khoi phuc thu dat: $($a.Count) bang, so dong khop"
  }finally{ if((Invoke-Sql "SELECT DB_ID('$tam') i").Rows[0].i -isnot [DBNull]){[void](Invoke-Sql "DROP DATABASE [$tam]")} }
 }
 Get-ChildItem $dir -Filter "$($CSDL)_tudong_*.bak" -ErrorAction SilentlyContinue|Sort-Object Name -Descending|Select-Object -Skip $GiuLai|Remove-Item
}finally{$cn.Close()}

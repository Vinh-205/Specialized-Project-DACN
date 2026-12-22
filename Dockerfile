# Đóng gói website để chạy trên Render (hoặc máy chủ Docker bất kỳ).
# Chuỗi kết nối truyền qua biến môi trường ConnectionStrings__DefaultConnection, không nằm trong ảnh.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY QuanLySuCoMayTinh/QuanLySuCoMayTinh.csproj QuanLySuCoMayTinh/
RUN dotnet restore QuanLySuCoMayTinh/QuanLySuCoMayTinh.csproj -r linux-x64 -p:PublishReadyToRun=true
COPY QuanLySuCoMayTinh/ QuanLySuCoMayTinh/
RUN dotnet publish QuanLySuCoMayTinh/QuanLySuCoMayTinh.csproj -c Release -r linux-x64 --self-contained false --no-restore -p:PublishReadyToRun=true -o /out \
 && rm -f /out/appsettings.example.json /out/appsettings.Development.example.json
COPY AI-Models/ /out/AI-Models/
# Nơi build không hỗ trợ Git LFS chỉ có tệp con trỏ: tải mô hình thật từ GitHub rồi đối chiếu mã băm ghi trong con trỏ.
ARG KHO_LFS=https://media.githubusercontent.com/media/Vinh-205/Specialized-Project-DACN/main
RUN f=/out/AI-Models/SongNgu/song_ngu_int8.onnx; \
    if [ "$(stat -c %s "$f")" -lt 1000 ]; then \
      ma=$(sed -n 's/^oid sha256://p' "$f"); \
      curl -fsSL --retry 3 "$KHO_LFS/AI-Models/SongNgu/song_ngu_int8.onnx" -o /tmp/m.onnx && echo "$ma  /tmp/m.onnx" | sha256sum -c - && mv /tmp/m.onnx "$f"; \
    fi

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build --chown=app:app /out ./
ENV ASPNETCORE_HTTP_PORTS=8080 AI__ModelRoot=/app/AI-Models DOTNET_gcConcurrent=0 DOTNET_TieredPGO=0
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "QuanLySuCoMayTinh.dll"]

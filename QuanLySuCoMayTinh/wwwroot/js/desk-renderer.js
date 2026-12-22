/* Shared by the keycaps, workflow marker and DeskAI. Use the same Three.js
   meshes, cameras and animation even if the browser cannot create a GL context. */
(() => {
    const T = window.THREE;
    if (!T) return;

    window.createDeskRenderer = (canvas, onLoss) => {
        const options = { alpha:true, antialias:true, premultipliedAlpha:true };
        for (const type of ['webgl2','webgl']) {
            let context;
            try { context = canvas.getContext(type, options); } catch { continue; }
            if (!context) continue;
            try {
                const renderer = new T.WebGLRenderer({canvas, context, ...options});
                canvas.dataset.renderer = type;
                canvas.addEventListener('webglcontextlost', event => {
                    event.preventDefault();
                    // A canvas already bound to GL cannot switch to a 2D context.
                    const replacement = canvas.cloneNode(false);
                    canvas.replaceWith(replacement);
                    renderer.dispose();
                    onLoss(softwareRenderer(replacement));
                }, {once:true});
                return renderer;
            } catch {
                const replacement = canvas.cloneNode(false);
                canvas.replaceWith(replacement);
                return softwareRenderer(replacement);
            }
        }
        return softwareRenderer(canvas);
    };

    // The three scenes need only front-facing triangles, directional + sky
    // lighting and a canvas texture on the orthographic keycaps.
    function softwareRenderer(canvas) {
        const ctx = canvas.getContext('2d', {alpha:true});
        canvas.dataset.renderer = 'cpu';
        let width, height, frame, pixels, depth, ratio = 1;
        const mapping = new T.Matrix4(), projection = new T.Matrix4(), normalMatrix = new T.Matrix3();
        const point = new T.Vector3(), normal = new T.Vector3(), eye = new T.Vector3();
        const lights = [], textures = new WeakMap();
        let sky;
        // Interleaved screen x/y, depth, lit RGB, texture x/y and specular.
        const stride = 9;
        let vertices = new Float32Array(0);

        function resize(w,h,dpr) {
            const scale = Math.min(dpr, Math.sqrt(2150000 / (w*h)));
            const x = Math.max(1,Math.round(w*scale)), y = Math.max(1,Math.round(h*scale));
            if (width === x && height === y) return;
            canvas.width = width = x;
            canvas.height = height = y;
            frame = ctx.createImageData(width,height);
            pixels = frame.data;
            depth = new Float32Array(width*height);
        }

        function texture(map) {
            if (!map) return null;
            if (!textures.has(map)) {
                // Pre-filter small key legends once to avoid shimmer while they rotate.
                const c = document.createElement('canvas');
                c.height = 256;
                c.width = Math.round(c.height * map.image.width/map.image.height);
                const pen = c.getContext('2d');
                pen.imageSmoothingQuality = 'high';
                pen.drawImage(map.image,0,0,c.width,c.height);
                textures.set(map,pen.getImageData(0,0,c.width,c.height));
            }
            return textures.get(map);
        }

        function triangle(i,j,k,tex,alpha) {
            const v = vertices;
            const ax=v[i], ay=v[i+1], bx=v[j]-ax, by=v[j+1]-ay, cx=v[k]-ax, cy=v[k+1]-ay;
            const area=bx*cy-by*cx;
            if (area >= -.001) return; // projected Y points downwards
            const x0=Math.max(0, Math.ceil(ax+Math.min(0,bx,cx)));
            const x1=Math.min(width-1, Math.floor(ax+Math.max(0,bx,cx)));
            const y0=Math.max(0, Math.ceil(ay+Math.min(0,by,cy)));
            const y1=Math.min(height-1, Math.floor(ay+Math.max(0,by,cy)));
            const du=cy/area, dv=-by/area;
            for (let y=y0; y<=y1; y++) {
                let u=(x0-ax)*du-(y-ay)*cx/area, b=(x0-ax)*dv+(y-ay)*bx/area;
                let idx=y*width+x0;
                for(let x=x0;x<=x1;x++,idx++,u+=du,b+=dv) {
                    const a=1-u-b;
                    if (u<-.00001 || b<-.00001 || a<-.00001) continue;
                    const z=a*v[i+2]+u*v[j+2]+b*v[k+2];
                    if (z>=depth[idx]) continue;
                    depth[idx]=z;
                    let r=a*v[i+3]+u*v[j+3]+b*v[k+3];
                    let g=a*v[i+4]+u*v[j+4]+b*v[k+4];
                    let blue=a*v[i+5]+u*v[j+5]+b*v[k+5];
                    if (tex) {
                        const xTex=Math.round(a*v[i+6]+u*v[j+6]+b*v[k+6]);
                        const yTex=Math.round(a*v[i+7]+u*v[j+7]+b*v[k+7]);
                        const t=4*(yTex*tex.width+xTex);
                        const shine=a*v[i+8]+u*v[j+8]+b*v[k+8];
                        r=r*tex.data[t]+shine;
                        g=g*tex.data[t+1]+shine;
                        blue=blue*tex.data[t+2]+shine;
                    }
                    const p=idx*4;
                    pixels[p]=r; pixels[p+1]=g; pixels[p+2]=blue; pixels[p+3]=alpha;
                }
            }
        }

        function draw(mesh) {
            if (!mesh.isMesh || !mesh.material.opacity) return;
            const {geometry,material:mat} = mesh;
            const {position,normal:normals,uv} = geometry.attributes;
            const tex = texture(mat.map), vCount=position.count;
            if (vertices.length<vCount*stride) vertices=new Float32Array(vCount*stride);
            const v=vertices, color=mat.color;
            mapping.multiplyMatrices(projection,mesh.matrixWorld);
            normalMatrix.getNormalMatrix(mesh.matrixWorld);
            const gloss=mat.shininess || 46;
            const reflect=mat.specular;
            const glow=tex ? mat.emissive.g*115 : 0;
            for (let i=0; i<vCount; i++) {
                const p=i*stride;
                point.fromBufferAttribute(position,i).applyMatrix4(mapping);
                v[p]=(point.x+1)*width*.5;
                v[p+1]=(1-point.y)*height*.5;
                v[p+2]=point.z;
                if (mat.isMeshBasicMaterial) {
                    v[p+3]=255*color.r; v[p+4]=255*color.g; v[p+5]=255*color.b;
                    continue;
                }
                normal.fromBufferAttribute(normals,i).applyNormalMatrix(normalMatrix);
                const top=(normal.y+1)*.5*sky.intensity, base=sky.intensity-top;
                let r=sky.color.r*top+sky.groundColor.r*base;
                let g=sky.color.g*top+sky.groundColor.g*base;
                let b=sky.color.b*top+sky.groundColor.b*base;
                let highlight=0;
                for (let j=0;j<lights.length;j++) {
                    const light=lights[j], brightness=normal.dot(light.dir)*light.intensity;
                    if (brightness<=0) continue;
                    r+=brightness*light.color.r;
                    g+=brightness*light.color.g;
                    b+=brightness*light.color.b;
                    const alignment=normal.dot(light.half);
                    if (alignment>.78) highlight+=brightness*Math.pow(alignment,gloss);
                }
                if (tex) {
                    v[p+3]=Math.sqrt(r); v[p+4]=Math.sqrt(g); v[p+5]=Math.sqrt(b);
                    v[p+6]=uv.getX(i)*(tex.width-1);
                    v[p+7]=(1-uv.getY(i))*(tex.height-1);
                    v[p+8]=highlight*75+glow;
                } else {
                    const spec=highlight*(gloss+2)*.105;
                    v[p+3]=255*(r*color.r+spec*(reflect?.r??.09));
                    v[p+4]=255*(g*color.g+spec*(reflect?.g??.13));
                    v[p+5]=255*(b*color.b+spec*(reflect?.b??.18));
                }
            }
            const index=geometry.index?.array, alpha=255*mat.opacity;
            if (index) {
                for(let n=0;n<index.length;n+=3)
                    triangle(stride*index[n],stride*index[n+1],stride*index[n+2],tex,alpha);
            } else {
                for(let n=0;n<vCount;n+=3)
                    triangle(n*stride,(n+1)*stride,(n+2)*stride,tex,alpha);
            }
        }

        function render(scene,camera) {
            if (!frame) resize(canvas.width,canvas.height,1);
            scene.updateMatrixWorld();
            camera.updateMatrixWorld();
            projection.multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse);
            if (!sky) {
                sky=scene.children.find(child=>child.isHemisphereLight);
                eye.copy(camera.position).normalize();
                for(const light of scene.children) {
                    if (!light.isDirectionalLight) continue;
                    const dir=light.position.clone().normalize();
                    lights.push({dir, half:dir.clone().add(eye).normalize(), color:light.color, intensity:light.intensity});
                }
            }
            pixels.fill(0);
            depth.fill(Infinity);
            scene.traverseVisible(draw);
            ctx.putImageData(frame,0,0);
        }
        return {
            isSoftware:true, domElement:canvas, render,
            setDrawingBufferSize:resize,
            setPixelRatio(value) { ratio=value; },
            setSize(w,h) { resize(w,h,ratio); }
        };
    }
})();

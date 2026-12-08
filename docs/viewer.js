(function () {
  'use strict';

  /* ---------------- before / after slider ---------------- */
  const compare = document.getElementById('compare');
  const slider = document.getElementById('slider');
  if (compare && slider) {
    const update = () => compare.style.setProperty('--pct', slider.value + '%');
    slider.addEventListener('input', update);
    update();
  }

  /* ---------------- WebGL panorama ---------------- */
  const canvas = document.getElementById('pano');
  const loading = document.getElementById('pano-loading');
  if (!canvas) return;

  const gl = canvas.getContext('webgl', {
    antialias: true,
    alpha: false,
    premultipliedAlpha: false
  });

  if (!gl) {
    if (loading) loading.textContent = '当前浏览器不支持 WebGL';
    return;
  }

  const vsSource = [
    'attribute vec3 aPos;',
    'attribute vec2 aUv;',
    'uniform mat4 uProj;',
    'uniform mat4 uView;',
    'varying vec2 vUv;',
    'void main() {',
    '  vUv = aUv;',
    '  gl_Position = uProj * uView * vec4(aPos, 1.0);',
    '}'
  ].join('\n');

  const fsSource = [
    'precision mediump float;',
    'varying vec2 vUv;',
    'uniform sampler2D uTex;',
    'void main() {',
    '  gl_FragColor = texture2D(uTex, vUv);',
    '}'
  ].join('\n');

  function compile(type, source) {
    const sh = gl.createShader(type);
    gl.shaderSource(sh, source);
    gl.compileShader(sh);
    if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) {
      console.error(gl.getShaderInfoLog(sh));
      throw new Error('Shader compile failed');
    }
    return sh;
  }

  const program = gl.createProgram();
  gl.attachShader(program, compile(gl.VERTEX_SHADER, vsSource));
  gl.attachShader(program, compile(gl.FRAGMENT_SHADER, fsSource));
  gl.linkProgram(program);

  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    console.error(gl.getProgramInfoLog(program));
    if (loading) loading.textContent = '查看器初始化失败';
    return;
  }

  gl.useProgram(program);

  const aPos = gl.getAttribLocation(program, 'aPos');
  const aUv = gl.getAttribLocation(program, 'aUv');
  const uProj = gl.getUniformLocation(program, 'uProj');
  const uView = gl.getUniformLocation(program, 'uView');
  const uTex = gl.getUniformLocation(program, 'uTex');

  // Sphere mesh, camera sits at the centre.
  const LAT = 64;
  const LON = 128;
  const positions = [];
  const uvs = [];
  const indices = [];

  for (let i = 0; i <= LAT; i++) {
    const v = i / LAT;
    const lat = (v - 0.5) * Math.PI;
    for (let j = 0; j <= LON; j++) {
      const u = j / LON;
      // u = 0.5 faces -Z (the initial camera forward); seam sits behind.
      const lon = -u * Math.PI * 2;
      const x = Math.cos(lat) * Math.sin(lon);
      const y = Math.sin(lat);
      const z = Math.cos(lat) * Math.cos(lon);
      positions.push(x, y, z);
      uvs.push(u, v);
    }
  }

  for (let i = 0; i < LAT; i++) {
    for (let j = 0; j < LON; j++) {
      const a = i * (LON + 1) + j;
      const b = a + LON + 1;
      indices.push(a, b, a + 1, a + 1, b, b + 1);
    }
  }

  const posBuf = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, posBuf);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(positions), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(aPos);
  gl.vertexAttribPointer(aPos, 3, gl.FLOAT, false, 0, 0);

  const uvBuf = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, uvBuf);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(uvs), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(aUv);
  gl.vertexAttribPointer(aUv, 2, gl.FLOAT, false, 0, 0);

  const idxBuf = gl.createBuffer();
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, idxBuf);
  gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(indices), gl.STATIC_DRAW);

  gl.disable(gl.CULL_FACE);
  gl.disable(gl.DEPTH_TEST);

  const texture = gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D, texture);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);

  let dirty = true;

  const img = new Image();
  img.onload = function () {
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, img);
    if (loading) loading.style.display = 'none';
    dirty = true;
  };
  img.onerror = function () {
    if (loading) loading.textContent = '全景图加载失败';
  };
  img.src = 'panorama.jpg';

  let yaw = 0;
  let pitch = -0.10;
  const PITCH_LIMIT = 1.35;
  let fov = 75 * Math.PI / 180;

  function perspective(fovy, aspect, near, far) {
    const f = 1 / Math.tan(fovy / 2);
    return new Float32Array([
      f / aspect, 0, 0, 0,
      0, f, 0, 0,
      0, 0, (far + near) / (near - far), -1,
      0, 0, (2 * far * near) / (near - far), 0
    ]);
  }

  function viewMatrix(yaw, pitch) {
    const cp = Math.cos(pitch);
    const sp = Math.sin(pitch);
    const cy = Math.cos(yaw);
    const sy = Math.sin(yaw);

    const fx = sy * cp;
    const fy = sp;
    const fz = -cy * cp;

    const rx = cy;
    const ry = 0;
    const rz = sy;

    const ux = ry * fz - rz * fy;
    const uy = rz * fx - rx * fz;
    const uz = rx * fy - ry * fx;

    return new Float32Array([
      rx, ux, -fx, 0,
      ry, uy, -fy, 0,
      rz, uz, -fz, 0,
      0, 0, 0, 1
    ]);
  }

  function resize() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const w = Math.max(1, Math.floor(canvas.clientWidth * dpr));
    const h = Math.max(1, Math.floor(canvas.clientHeight * dpr));
    if (canvas.width !== w || canvas.height !== h) {
      canvas.width = w;
      canvas.height = h;
      gl.viewport(0, 0, w, h);
      dirty = true;
    }
  }

  function draw() {
    resize();
    if (!dirty) return;

    gl.clearColor(0.02, 0.024, 0.02, 1);
    gl.clear(gl.COLOR_BUFFER_BIT);

    const aspect = canvas.width / canvas.height;
    gl.uniformMatrix4fv(uProj, false, perspective(fov, aspect, 0.1, 10));
    gl.uniformMatrix4fv(uView, false, viewMatrix(yaw, pitch));

    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.uniform1i(uTex, 0);

    gl.drawElements(gl.TRIANGLES, indices.length, gl.UNSIGNED_SHORT, 0);
    dirty = false;
  }

  function loop() {
    draw();
    requestAnimationFrame(loop);
  }
  requestAnimationFrame(loop);

  let dragging = false;
  let lastX = 0;
  let lastY = 0;

  canvas.addEventListener('pointerdown', function (e) {
    dragging = true;
    lastX = e.clientX;
    lastY = e.clientY;
    if (canvas.setPointerCapture) canvas.setPointerCapture(e.pointerId);
  });

  canvas.addEventListener('pointermove', function (e) {
    if (!dragging) return;
    const dx = e.clientX - lastX;
    const dy = e.clientY - lastY;
    lastX = e.clientX;
    lastY = e.clientY;

    yaw -= dx * 0.005;
    pitch += dy * 0.005;
    pitch = Math.max(-PITCH_LIMIT, Math.min(PITCH_LIMIT, pitch));
    dirty = true;
  });

  function endDrag(e) {
    dragging = false;
    if (e && e.pointerId !== undefined && canvas.hasPointerCapture &&
        canvas.hasPointerCapture(e.pointerId)) {
      canvas.releasePointerCapture(e.pointerId);
    }
  }

  canvas.addEventListener('pointerup', endDrag);
  canvas.addEventListener('pointercancel', endDrag);
  canvas.addEventListener('pointerleave', endDrag);

  canvas.addEventListener('wheel', function (e) {
    e.preventDefault();
    fov += e.deltaY * 0.0006;
    fov = Math.max(0.55, Math.min(1.5, fov));
    dirty = true;
  }, { passive: false });

  window.addEventListener('resize', function () {
    dirty = true;
  });
})();

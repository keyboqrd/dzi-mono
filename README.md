# Dzi Mono

---

A web application for uploading, processing, and viewing high-resolution images using Deep Zoom Image (DZI) technology.

- **Upload** — Drag and drop large images (JPG, PNG, TIFF, BMP, WebP) via the browser.
- **Generate** — The .NET backend uses **libvips** to generate a DZI tile pyramid and thumbnail in the background, with real-time progress updates over SignalR.
- **View** — Browse a gallery of processed images or explore any image with smooth, zoomable navigation powered by **OpenSeadragon**.

Stack: Vue 3 + OpenSeadragon (Frontend) / .NET 10 (Web API + SignalR, libvips) (Backend).

---

一个用于上传、处理和浏览高分辨率图像的 Web 应用，采用 Deep Zoom Image (DZI) 技术。

- **上传** — 通过浏览器拖放上传大图（JPG、PNG、TIFF、BMP、WebP）。
- **生成** — .NET 后端使用 **libvips** 在后台生成 DZI 瓦片金字塔和缩略图，并通过 SignalR 实时推送生成进度。
- **浏览** — 画廊模式浏览已处理图片，或使用 **OpenSeadragon** 进行流畅的深缩放查看。

技术栈：Vue 3 + OpenSeadragon（前端）/ .NET 10（Web API + SignalR、libvips）（后端）。

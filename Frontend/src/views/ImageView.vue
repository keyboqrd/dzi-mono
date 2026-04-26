<script setup lang="ts">
import { onMounted, onBeforeUnmount } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useImageStore } from '@/stores/image'
import OpenSeadragon from 'openseadragon'

const route = useRoute()
const router = useRouter()
const imageStore = useImageStore()

const imageId = route.params.id as string
const image = imageStore.images.find(i => i.id === imageId)

if (!image) {
  router.push('/')
}

let viewer: any = null

const formatDimensions = (w: number, h: number) => `${w.toLocaleString()} x ${h.toLocaleString()}`

const initViewer = () => {
  if (!image) return

  viewer = OpenSeadragon({
    id: 'openseadragon-viewer',
    tileSources: imageStore.getDziUrl(image.id),
    prefixUrl: 'https://cdnjs.cloudflare.com/ajax/libs/openseadragon/4.1.0/images/',
    showNavigator: true,
    showZoomControl: true,
    showHomeControl: true,
    showFullPageControl: true,
    showSequenceControl: true,
    minZoomLevel: 1,
    defaultZoomLevel: 1,
    visibilityRatio: 1,
    constrainDuringPan: true,
    animationTime: 0.5,
    blendTime: 0.1,
    gestureSettingsMouse: {
      clickToZoom: true,
      dblClickToZoom: false,
      scrollToZoom: true
    },
    gestureSettingsTouch: {
      clickToZoom: false,
      dblClickToZoom: true,
      scrollToZoom: false,
      pinchToZoom: true
    }
  })

  viewer.addHandler('open-failed', () => {
    alert('Failed to load image tiles')
  })
}

const destroyViewer = () => {
  if (viewer) {
    viewer.destroy()
  }
}

const handleClose = () => {
  router.push('/')
}

const handleDelete = async () => {
  if (!image) return
  if (confirm('Are you sure you want to delete this image?')) {
    const success = await imageStore.deleteImage(image.id)
    if (success) {
      router.push('/')
    }
  }
}

const handleKeydown = (e: KeyboardEvent) => {
  if (e.key === 'Escape') {
    handleClose()
  }
}

onMounted(() => {
  initViewer()
  document.addEventListener('keydown', handleKeydown)
})

onBeforeUnmount(() => {
  destroyViewer()
  document.removeEventListener('keydown', handleKeydown)
})
</script>

<template>
  <div class="viewer-section">
    <header class="viewer-header">
      <div class="viewer-title-row">
        <button class="btn btn-secondary" @click="handleClose">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="currentColor">
            <path d="M11.354 1.646a.5.5 0 0 1 0 .708L5.707 8l5.647 5.646a.5.5 0 0 1-.708.708l-6-6a.5.5 0 0 1 0-.708l6-6a.5.5 0 0 1 .708 0z"/>
          </svg>
        </button>
        <h2 class="viewer-title" v-if="image">{{ image.fileName }}</h2>
        <span class="viewer-info" v-if="image">{{ formatDimensions(image.width, image.height) }}</span>
      </div>
      <div class="header-actions">
        <button class="btn btn-danger" @click="handleDelete">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="currentColor">
            <path d="M5.5 5.5A.5.5 0 0 1 6 6v6a.5.5 0 0 1-1 0V6a.5.5 0 0 1 .5-.5zm2.5 0a.5.5 0 0 1 .5.5v6a.5.5 0 0 1-1 0V6a.5.5 0 0 1 .5-.5zm3 .5a.5.5 0 0 0-1 0v6a.5.5 0 0 0 1 0V6z"/>
            <path d="M14.5 3a1 1 0 0 1-1 1H13v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V4h-.5a1 1 0 0 1-1-1V2a1 1 0 0 1 1-1H6a1 1 0 0 1 1-1h2a1 1 0 0 1 1 1h3.5a1 1 0 0 1 1 1v1zM4.118 4 4 4.059V13a1 1 0 0 0 1 1h5a1 1 0 0 0 1-1V4.059L11.882 4H4.118zM2.5 3V2h11v1h-11z"/>
          </svg>
          Delete
        </button>
      </div>
    </header>
    <div class="viewer-container">
      <div id="openseadragon-viewer"></div>
    </div>
  </div>
</template>

<style scoped>
.viewer-section {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: var(--bg-primary);
  z-index: 200;
  display: flex;
  flex-direction: column;
}

.viewer-header {
  background: var(--bg-secondary);
  border-bottom: 1px solid var(--border-color);
  padding: 1rem 2rem;
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.viewer-title-row {
  display: flex;
  align-items: center;
  gap: 1rem;
}

.viewer-title {
  font-size: 1rem;
  font-weight: 500;
  color: var(--text-primary);
}

.viewer-info {
  font-size: 0.875rem;
  color: var(--text-secondary);
}

.viewer-container {
  flex: 1;
  position: relative;
  overflow: hidden;
}

#openseadragon-viewer {
  width: 100%;
  height: 100%;
}

.btn {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.5rem 1rem;
  font-size: 0.875rem;
  font-weight: 500;
  border-radius: 6px;
  border: 1px solid transparent;
  cursor: pointer;
  transition: all var(--transition-speed);
}

.btn-secondary {
  background: var(--bg-tertiary);
  color: var(--text-primary);
  border-color: var(--border-color);
}

.btn-secondary:hover {
  background: var(--border-color);
}

.btn-danger {
  background: transparent;
  color: var(--error-color);
  border-color: var(--border-color);
}

.btn-danger:hover {
  background: var(--error-color);
  color: #fff;
}

.header-actions {
  display: flex;
  gap: 1rem;
}
</style>

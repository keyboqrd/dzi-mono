<script setup lang="ts">
import { ref, watch, onUnmounted } from 'vue'
import * as signalR from '@microsoft/signalr'
import type { ProgressMessage } from '@/types/image'
import { useImageStore } from '@/stores/image'

const imageStore = useImageStore()

const fileInput = ref<HTMLInputElement | null>(null)
const isDragOver = ref(false)
const isGenerating = ref(false)
const currentImageId = ref<string | null>(null)
const signalRMessage = ref<ProgressMessage | undefined>(undefined)

let connection: signalR.HubConnection | null = null

const MAX_FILE_SIZE = 5 * 1024 * 1024 * 1024

const VALID_TYPES = [
  'image/jpeg',
  'image/png',
  'image/tiff',
  'image/bmp',
  'image/webp'
]

const VALID_EXTS = ['jpg', 'jpeg', 'png', 'tiff', 'tif', 'bmp', 'webp']

const isValidFileType = (file: File) => {
  const ext = file.name.split('.').pop()!.toLowerCase()
  return VALID_TYPES.includes(file.type) || VALID_EXTS.includes(ext)
}

const cleanup = () => {
  if (connection) {
    connection.stop().catch(() => {})
    connection = null
  }
  currentImageId.value = null
}

const handleFiles = async (files: FileList) => {
  const file = files[0]
  if (!file) return

  if (!isValidFileType(file)) {
    alert('Invalid file type. Please upload JPG, PNG, TIFF, BMP, or WEBP.')
    return
  }

  if (file.size > MAX_FILE_SIZE) {
    alert('File too large. Maximum size is 5GB.')
    return
  }

  const imageId = crypto.randomUUID()
  currentImageId.value = imageId
  signalRMessage.value = undefined
  isGenerating.value = true

  // Connect on demand, passing imageId in query string so server auto-joins the group
  connection = new signalR.HubConnectionBuilder()
    .withUrl(`/hubs/progress?imageId=${imageId}`, {
      transport: signalR.HttpTransportType.WebSockets
    })
    .build()

  connection.on('ReceiveProgress', (message: ProgressMessage) => {
    signalRMessage.value = { ...message }
  })

  try {
    await connection.start()
    await imageStore.uploadFile(file, imageId)
  } catch (error) {
    isGenerating.value = false
    cleanup()
    alert(error instanceof Error ? error.message : 'Upload failed')
    imageStore.resetUpload()
  }
}

const handleClick = () => {
  fileInput.value?.click()
}

const handleFileChange = (event: Event) => {
  const target = event.target as HTMLInputElement
  if (target.files?.length) {
    handleFiles(target.files)
    target.value = ''
  }
}

const handleDragover = (event: DragEvent) => {
  event.preventDefault()
  isDragOver.value = true
}

const handleDragleave = () => {
  isDragOver.value = false
}

const handleDrop = (event: DragEvent) => {
  event.preventDefault()
  isDragOver.value = false
  if (event.dataTransfer?.files.length) {
    handleFiles(event.dataTransfer.files)
  }
}

watch(signalRMessage, (message) => {
  if (!message || !currentImageId.value) return
  if (message.imageId !== currentImageId.value) return

  if (message.status === 'Completed') {
    isGenerating.value = false
    cleanup()
    imageStore.fetchImages()
  } else if (message.status === 'Failed') {
    isGenerating.value = false
    cleanup()
    alert(`Tile generation failed: ${message.errorMessage || 'Unknown error'}`)
    imageStore.resetUpload()
  }
})

onUnmounted(() => {
  cleanup()
})
</script>

<template>
  <section class="upload-section">
    <div
      class="upload-zone"
      :class="{ 'drag-over': isDragOver, disabled: isGenerating }"
      @click="!isGenerating && handleClick()"
      @dragover="handleDragover"
      @dragleave="handleDragleave"
      @drop="isGenerating || handleDrop($event)"
    >
      <div class="upload-icon">
        <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5">
          <path d="M3 16.5v2.25A2.25 2.25 0 0 0 5.25 21h13.5A2.25 2.25 0 0 0 21 18.75V16.5m-13.5-9L12 3m0 0 4.5 4.5M12 3v13.5"/>
        </svg>
      </div>
      <p class="upload-text">
        Drop your image here, or <span class="accent">browse</span>
      </p>
      <p class="upload-hint">Supports large images up to 5GB</p>
      <p class="upload-formats">JPG, PNG, TIFF, BMP, WEBP</p>
      <input
        ref="fileInput"
        type="file"
        class="file-input-hidden"
        accept=".jpg,.jpeg,.png,.tiff,.tif,.bmp,.webp"
        @change="handleFileChange"
      >
    </div>

    <div v-if="imageStore.isUploading" class="progress-container">
      <div class="progress-label">
        <span class="progress-title">Uploading</span>
        <span class="progress-percent">{{ imageStore.uploadProgress }}%</span>
      </div>
      <div class="progress-bar">
        <div class="progress-fill" :style="{ width: `${imageStore.uploadProgress}%` }"></div>
      </div>
    </div>

    <div v-if="isGenerating" class="progress-container">
      <div class="progress-label">
        <span class="progress-title">Generating tiles</span>
      </div>
      <div class="progress-bar">
        <div class="progress-fill progress-indeterminate"></div>
      </div>
    </div>
  </section>
</template>

<style scoped>
.upload-section {
  margin-bottom: 2rem;
}

.upload-zone {
  border: 2px dashed var(--border-color);
  border-radius: 12px;
  padding: 3rem 2rem;
  text-align: center;
  background: var(--bg-secondary);
  transition: all var(--transition-speed);
  cursor: pointer;
}

.upload-zone:hover,
.upload-zone.drag-over {
  border-color: var(--accent-color);
  background: rgba(88, 166, 255, 0.05);
}

.upload-zone.disabled {
  opacity: 0.5;
  cursor: not-allowed;
  pointer-events: none;
}

.upload-icon {
  font-size: 3rem;
  color: var(--text-secondary);
  margin-bottom: 1rem;
}

.upload-text {
  font-size: 1.125rem;
  color: var(--text-primary);
  margin-bottom: 0.5rem;
}

.upload-text .accent {
  color: var(--accent-color);
}

.upload-hint {
  font-size: 0.875rem;
  color: var(--text-secondary);
}

.upload-formats {
  margin-top: 0.75rem;
  font-size: 0.75rem;
  color: var(--text-secondary);
}

.progress-container {
  margin-top: 1.5rem;
}

.progress-label {
  display: flex;
  justify-content: space-between;
  margin-bottom: 0.5rem;
}

.progress-title {
  font-size: 0.875rem;
  color: var(--text-secondary);
}

.progress-percent {
  font-size: 0.875rem;
  font-weight: 600;
  color: var(--text-primary);
}

.progress-bar {
  height: 8px;
  background: var(--bg-tertiary);
  border-radius: 4px;
  overflow: hidden;
}

.progress-fill {
  height: 100%;
  background: linear-gradient(90deg, var(--accent-color), var(--accent-hover));
  border-radius: 4px;
  transition: width 0.3s ease;
}

.progress-indeterminate {
  width: 30%;
  animation: indeterminate 1.5s infinite ease-in-out;
}

@keyframes indeterminate {
  0% { transform: translateX(-100%); }
  100% { transform: translateX(400%); }
}

.file-input-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  opacity: 0;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}
</style>

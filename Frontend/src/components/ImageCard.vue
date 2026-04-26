<script setup lang="ts">
import { computed } from 'vue'
import { useSignalR } from '@/composables/useSignalR'
import type { Image } from '@/types/image'

interface Props {
  image: Image
  formatBytes: (bytes: number) => string
  formatDate: (dateString: string) => string
  formatDimensions: (width: number, height: number) => string
}

const props = defineProps<Props>()

const emit = defineEmits<{
  select: [imageId: string]
  delete: [imageId: string]
}>()

const { getProgress } = useSignalR()

const progress = computed(() => getProgress(props.image.id))
const isGenerating = computed(() => {
  const p = progress.value
  return p && p.status === 'Processing'
})

const getThumbnailUrl = (id: string) => {
  return `/api/images/${id}/thumbnail`
}
</script>

<template>
  <div class="image-card" @click="emit('select', image.id)">
    <div class="thumbnail-wrapper">
      <img
        class="image-thumbnail"
        :src="getThumbnailUrl(image.id)"
        :alt="image.fileName"
        loading="lazy"
      >
      <div v-if="isGenerating" class="generating-overlay">
        <div class="generating-spinner"></div>
        <span class="generating-text">{{ progress?.progressPercent }}%</span>
      </div>
    </div>
    <div class="image-info">
      <h3 class="image-name" :title="image.fileName">{{ image.fileName }}</h3>
      <div class="image-meta">
        <span class="image-meta-item">
          <svg width="12" height="12" viewBox="0 0 16 16" fill="currentColor">
            <path d="M16 8A8 8 0 1 1 0 8a8 8 0 0 1 16 0zM8 4a.5.5 0 0 1 .5.5v3h3a.5.5 0 0 1 0 1h-3v3a.5.5 0 0 1-1 0v-3h-3a.5.5 0 0 1 0-1h3v-3A.5.5 0 0 1 8 4z"/>
          </svg>
          <span v-if="isGenerating">Generating tiles...</span>
          <span v-else>{{ formatDimensions(image.width, image.height) }}</span>
        </span>
        <span class="image-meta-item">
          <svg width="12" height="12" viewBox="0 0 16 16" fill="currentColor">
            <path d="M3.5 3a.5.5 0 0 1 .5.5v10a.5.5 0 0 1-.5.5h-2a.5.5 0 0 1-.5-.5v-10a.5.5 0 0 1 .5-.5h2zm11 0a.5.5 0 0 1 .5.5v10a.5.5 0 0 1-.5.5h-2a.5.5 0 0 1-.5-.5v-10a.5.5 0 0 1 .5-.5h2z"/>
          </svg>
          {{ formatBytes(image.fileSize) }}
        </span>
        <span class="image-meta-item">
          <svg width="12" height="12" viewBox="0 0 16 16" fill="currentColor">
            <path d="M8 3.5a.5.5 0 0 0-1 0V9a.5.5 0 0 0 .252.434l3.5 2a.5.5 0 0 0 .496-.868L8 8.71V3.5z"/>
            <path d="M8 16A8 8 0 1 0 8 0a8 8 0 0 0 0 16zm7-8A7 7 0 1 1 1 8a7 7 0 0 1 14 0z"/>
          </svg>
          {{ formatDate(image.uploadDate) }}
        </span>
      </div>
    </div>
    <div class="image-actions">
      <button class="btn btn-danger btn-sm" @click.stop="emit('delete', image.id)">
        <svg width="14" height="14" viewBox="0 0 16 16" fill="currentColor">
          <path d="M5.5 5.5A.5.5 0 0 1 6 6v6a.5.5 0 0 1-1 0V6a.5.5 0 0 1 .5-.5zm2.5 0a.5.5 0 0 1 .5.5v6a.5.5 0 0 1-1 0V6a.5.5 0 0 1 .5-.5zm3 .5a.5.5 0 0 0-1 0v6a.5.5 0 0 0 1 0V6z"/>
          <path d="M14.5 3a1 1 0 0 1-1 1H13v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V4h-.5a1 1 0 0 1-1-1V2a1 1 0 0 1 1-1H6a1 1 0 0 1 1-1h2a1 1 0 0 1 1 1h3.5a1 1 0 0 1 1 1v1zM4.118 4 4 4.059V13a1 1 0 0 0 1 1h5a1 1 0 0 0 1-1V4.059L11.882 4H4.118zM2.5 3V2h11v1h-11z"/>
        </svg>
        Delete
      </button>
    </div>
  </div>
</template>

<style scoped>
.image-card {
  background: var(--bg-secondary);
  border: 1px solid var(--border-color);
  border-radius: 12px;
  overflow: hidden;
  transition: all var(--transition-speed);
  cursor: pointer;
}

.image-card:hover {
  border-color: var(--accent-color);
  box-shadow: var(--card-shadow);
  transform: translateY(-2px);
}

.thumbnail-wrapper {
  position: relative;
  width: 100%;
  aspect-ratio: 16 / 10;
  overflow: hidden;
}

.image-thumbnail {
  width: 100%;
  height: 100%;
  object-fit: cover;
  background: var(--bg-tertiary);
}

.generating-overlay {
  position: absolute;
  inset: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  color: #fff;
}

.generating-spinner {
  width: 32px;
  height: 32px;
  border: 3px solid rgba(255, 255, 255, 0.3);
  border-top-color: #fff;
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

.generating-text {
  font-size: 0.875rem;
  font-weight: 600;
}

.image-info {
  padding: 1rem;
}

.image-name {
  font-weight: 500;
  color: var(--text-primary);
  margin-bottom: 0.5rem;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.image-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  font-size: 0.75rem;
  color: var(--text-secondary);
}

.image-meta-item {
  display: flex;
  align-items: center;
  gap: 0.25rem;
}

.image-actions {
  padding: 0.75rem 1rem;
  border-top: 1px solid var(--border-color);
  display: flex;
  justify-content: flex-end;
  gap: 0.5rem;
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

.btn-danger {
  background: transparent;
  color: var(--error-color);
  border-color: var(--border-color);
}

.btn-danger:hover {
  background: var(--error-color);
  color: #fff;
}

.btn-sm {
  padding: 0.375rem 0.75rem;
  font-size: 0.8125rem;
}
</style>

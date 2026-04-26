<script setup lang="ts">
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useImageStore } from '@/stores/image'
import UploadZone from '@/components/UploadZone.vue'
import ImageCard from '@/components/ImageCard.vue'

const router = useRouter()
const imageStore = useImageStore()

onMounted(async () => {
  await imageStore.fetchImages()
})


const formatBytes = (bytes: number) => {
  if (bytes === 0) return '0 B'
  const k = 1024
  const sizes = ['B', 'KB', 'MB', 'GB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))
  return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i]
}

const formatDate = (dateString: string) => {
  const date = new Date(dateString)
  return date.toLocaleDateString('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric'
  })
}

const formatDimensions = (width: number, height: number) => {
  return `${width.toLocaleString()} x ${height.toLocaleString()}`
}

const handleImageSelect = (imageId: string) => {
  router.push(`/image/${imageId}`)
}

const handleDelete = async (imageId: string) => {
  if (confirm('Are you sure you want to delete this image?')) {
    const success = await imageStore.deleteImage(imageId)
    if (success) {
      await imageStore.fetchImages()
    }
  }
}

</script>

<template>
  <div class="gallery-container">
    <header class="header">
      <h1>DZI Tile Viewer</h1>
    </header>

    <main class="container">
      <UploadZone />

      <section class="gallery-section">
        <div class="gallery-header">
          <div>
            <h2 class="gallery-title">Gallery</h2>
            <span class="gallery-count">
              {{ imageStore.images.length }} image{{ imageStore.images.length !== 1 ? 's' : '' }}
            </span>
          </div>
        </div>

        <div v-if="!imageStore.hasImages" class="empty-state">
          <div class="empty-state-icon">
            <svg width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5">
              <rect x="3" y="3" width="18" height="18" rx="2" ry="2"/>
              <circle cx="8.5" cy="8.5" r="1.5"/>
              <path d="M21 15l-5-5L5 21"/>
            </svg>
          </div>
          <h3 class="empty-state-title">No images yet</h3>
          <p>Upload an image to get started</p>
        </div>

        <div v-else class="gallery-grid">
          <ImageCard
            v-for="image in imageStore.images"
            :key="image.id"
            :image="image"
            :format-bytes="formatBytes"
            :format-date="formatDate"
            :format-dimensions="formatDimensions"
            @select="handleImageSelect"
            @delete="handleDelete"
          />
        </div>
      </section>
    </main>
  </div>
</template>

<style scoped>
.gallery-container {
  min-height: 100vh;
  background-color: var(--bg-primary);
}

.header {
  background: var(--bg-secondary);
  border-bottom: 1px solid var(--border-color);
  padding: 1rem 2rem;
  position: sticky;
  top: 0;
  z-index: 100;
}

.header h1 {
  font-size: 1.5rem;
  font-weight: 600;
  color: var(--text-primary);
}

.container {
  max-width: 1600px;
  margin: 0 auto;
  padding: 2rem;
}

.gallery-section {
  margin-top: 2rem;
}

.gallery-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
}

.gallery-title {
  font-size: 1.25rem;
  font-weight: 600;
}

.gallery-count {
  font-size: 0.875rem;
  color: var(--text-secondary);
  margin-left: 0.75rem;
}

.gallery-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 1.5rem;
}

.empty-state {
  text-align: center;
  padding: 4rem 2rem;
  color: var(--text-secondary);
}

.empty-state-icon {
  font-size: 4rem;
  margin-bottom: 1rem;
  opacity: 0.5;
}

.empty-state-title {
  font-size: 1.25rem;
  color: var(--text-primary);
  margin-bottom: 0.5rem;
}
</style>

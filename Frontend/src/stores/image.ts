import { ref, computed } from 'vue'
import { defineStore } from 'pinia'
import type { Image } from '@/types/image'

export const useImageStore = defineStore('image', () => {
  const images = ref<Image[]>([])
  const uploadProgress = ref(0)
  const isUploading = ref(false)
  const uploadStatus = ref('')

  const hasImages = computed(() => images.value.length > 0)

  async function fetchImages() {
    try {
      const response = await fetch('/api/images')
      if (response.status === 404) {
        images.value = []
        return []
      }
      if (!response.ok) {
        throw new Error(`Failed to fetch images: ${response.statusText}`)
      }
      images.value = await response.json()
      return images.value
    } catch (error) {
      console.error('Error fetching images:', error)
      throw error
    }
  }

  async function deleteImage(id: string): Promise<boolean> {
    try {
      const response = await fetch(`/api/images/${id}`, {
        method: 'DELETE'
      })
      if (!response.ok) {
        throw new Error(`Failed to delete: ${response.statusText}`)
      }
      images.value = images.value.filter(img => img.id !== id)
      return true
    } catch (error) {
      console.error('Error deleting image:', error)
      return false
    }
  }

  async function uploadFile(file: File, imageId?: string, onProgress?: (progress: number, status: string) => void): Promise<{ id: string } | null> {
    const MAX_FILE_SIZE = 5 * 1024 * 1024 * 1024 // 5GB

    if (file.size > MAX_FILE_SIZE) {
      throw new Error('File too large. Maximum size is 5GB.')
    }

    isUploading.value = true
    uploadProgress.value = 0
    uploadStatus.value = 'Preparing upload...'

    return new Promise((resolve, reject) => {
      const formData = new FormData()
      formData.append('file', file)

      const xhr = new XMLHttpRequest()

      xhr.upload.addEventListener('progress', (e) => {
        if (e.lengthComputable) {
          const percent = Math.round((e.loaded / e.total) * 100)
          uploadProgress.value = percent
          uploadStatus.value = `Uploading: ${percent}%`
          onProgress?.(percent, uploadStatus.value)
        }
      })

      xhr.addEventListener('load', () => {
        isUploading.value = false
        if (xhr.status === 200 || xhr.status === 201) {
          const result = JSON.parse(xhr.responseText)
          uploadStatus.value = 'Upload complete!'
          resolve(result)
        } else {
          reject(new Error(xhr.responseText || 'Upload failed'))
        }
      })

      xhr.addEventListener('error', () => {
        isUploading.value = false
        reject(new Error('Network error during upload'))
      })

      const url = imageId ? `/api/upload?imageId=${imageId}` : '/api/upload'
      xhr.open('POST', url)
      xhr.send(formData)
    })
  }

  function getDziUrl(id: string) {
    return `/api/images/${id}/dzi`
  }

  function getThumbnailUrl(id: string) {
    return `/api/images/${id}/thumbnail`
  }

  function resetUpload() {
    isUploading.value = false
    uploadProgress.value = 0
    uploadStatus.value = ''
  }

  return {
    images,
    uploadProgress,
    isUploading,
    uploadStatus,
    hasImages,
    fetchImages,
    deleteImage,
    uploadFile,
    getDziUrl,
    getThumbnailUrl,
    resetUpload
  }
})

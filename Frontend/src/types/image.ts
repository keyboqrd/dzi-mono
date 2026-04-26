export interface Image {
  id: string
  fileName: string
  width: number
  height: number
  fileSize: number
  uploadDate: string
  generationCompletedDate?: string
  thumbnailUrl?: string
  dziUrl?: string
}

export interface ProgressMessage {
  imageId: string
  status: string
  progressPercent: number
  currentZoomLevel: number | null
  totalZoomLevels: number
  tilesGenerated: number
  totalTiles: number
  errorMessage?: string
}

export interface TileGenerationStatus {
  imageId: string
  status: string
  progressPercent: number
  currentZoomLevel: number | null
  totalZoomLevels: number
  tilesGenerated: number
  totalTiles: number
  errorMessage?: string
}

import * as signalR from '@microsoft/signalr'
import { ref, onUnmounted } from 'vue'
import type { ProgressMessage } from '@/types/image'

// Shared singleton connection and state
let connection: signalR.HubConnection | null = null
let handlerRegistered = false
const activeImageIds = new Set<string>()
const progressMap = ref<Map<string, ProgressMessage>>(new Map())

export function useSignalR() {
  const isConnected = ref(false)

  function getConnection(): signalR.HubConnection {
    if (connection) return connection

    connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/progress', {
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retryContext) => {
          if (retryContext.previousRetryCount === 0) return 1000
          if (retryContext.previousRetryCount === 1) return 3000
          return 5000
        }
      })
      .build()

    connection.onclose(() => {
      isConnected.value = false
    })

    connection.onreconnecting(() => {
      isConnected.value = false
    })

    connection.onreconnected(() => {
      isConnected.value = true
      for (const imageId of activeImageIds) {
        connection!.send('JoinImageGroup', imageId).catch(() => {})
      }
    })

    // Register handler only once, on module level shared progressMap
    if (!handlerRegistered) {
      handlerRegistered = true
      connection.on('ReceiveProgress', (message: ProgressMessage) => {
        progressMap.value.set(message.imageId, { ...message })
      })
    }

    return connection
  }

  async function start() {
    if (connection?.state === signalR.HubConnectionState.Connected) {
      isConnected.value = true
      return
    }

    const conn = getConnection()
    try {
      await conn.start()
      isConnected.value = true
    } catch {
      isConnected.value = false
    }
  }

  async function joinGroup(imageId: string) {
    const conn = getConnection()
    if (conn.state !== signalR.HubConnectionState.Connected) {
      await start()
    }
    activeImageIds.add(imageId)
    await conn.send('JoinImageGroup', imageId)
  }

  async function leaveGroup(imageId: string) {
    activeImageIds.delete(imageId)
    if (connection && connection.state === signalR.HubConnectionState.Connected) {
      await connection.send('LeaveImageGroup', imageId).catch(() => {})
    }
    progressMap.value.delete(imageId)
  }

  function getProgress(imageId: string): ProgressMessage | undefined {
    return progressMap.value.get(imageId)
  }

  function clearProgress(imageId: string) {
    progressMap.value.delete(imageId)
  }

  onUnmounted(async () => {
    // Don't stop the shared connection on individual component unmounts
  })

  return {
    isConnected,
    progressMap,
    start,
    joinGroup,
    leaveGroup,
    getProgress,
    clearProgress
  }
}

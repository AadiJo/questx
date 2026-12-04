// Pinia store for configuration state management

import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { ConfigResponse, ConfigUpdateRequest, SimpleResponse, StreamModeModel, AprilTagDetectorMode, CameraOrientation, RobotToQuest } from '../types'
import { configApi } from '../api/config'

export const useConfigStore = defineStore('config', () => {
  // State
  const config = ref<ConfigResponse | null>(null)
  const error = ref<string | null>(null)

  // Actions
  async function loadConfig() {
    error.value = null

    try {
      config.value = await configApi.getConfig()
      return true
    } catch (err) {
      if (err instanceof Error && err.message.includes('Failed to fetch')) {
        error.value = null
      } else {
        error.value = err instanceof Error ? err.message : 'Failed to load config'
      }
      return false
    }
  }

  // Sends a request and runs onSuccess if the server accepts it. Failures are
  // stored in error and reported as false.
  async function send(request: () => Promise<SimpleResponse>, onSuccess: () => unknown, failure = 'Failed to update') {
    try {
      const response = await request()
      if (response.success) {
        await onSuccess()
      }
      return response.success
    } catch (err) {
      error.value = err instanceof Error ? err.message : failure
      return false
    }
  }

  const update = (change: ConfigUpdateRequest) => send(() => configApi.updateConfig(change), loadConfig)

  const updateTeamNumber = (value: number) => update({ teamNumber: value })
  const updateDebugIpOverride = (value: string) => update({ debugIpOverride: value })
  const updateAllowedPoseResetTimeoutMs = (value: number) => update({ allowedPoseResetTimeoutMs: value })
  const updateEnableAutoStartOnBoot = (value: boolean) => update({ enableAutoStartOnBoot: value })
  const updateEnableDebugLogging = (value: boolean) => update({ enableDebugLogging: value })
  const updateEnablePassthroughStream = (value: boolean) => update({ enablePassthroughStream: value })
  const updateEnableHighQualityStream = (value: boolean) => update({ enableHighQualityStream: value })
  const updateCameraOrientation = (value: CameraOrientation) => update({ cameraOrientation: value })
  const updatePreviewScale = (value: number) => update({ previewScale: value })
  const updateRobotToQuest = (value: RobotToQuest) => update({ robotToQuest: value })
  const updateEnableAprilTagDetector = (value: boolean) => update({ enableAprilTagDetector: value })

  const updateStreamMode = (value: StreamModeModel) =>
    send(() => configApi.updateConfig({ streamMode: value }), () => {
      if (config.value) config.value.streamMode = value
    })

  const updateAprilTagDetectorMode = (value: AprilTagDetectorMode) =>
    send(() => configApi.updateConfig({ aprilTagDetectorMode: value }), () => {
      if (config.value) config.value.aprilTagDetectorMode = value
    })

  const resetToDefaults = () => send(() => configApi.resetConfig(), loadConfig, 'Failed to reset')

  return {
    // State
    config,
    error,

    // Actions
    loadConfig,
    updateTeamNumber,
    updateDebugIpOverride,
    updateAllowedPoseResetTimeoutMs,
    updateEnableAutoStartOnBoot,
    updateEnablePassthroughStream,
    updateEnableHighQualityStream,
    updateCameraOrientation,
    updatePreviewScale,
    updateEnableDebugLogging,
    updateRobotToQuest,
    updateStreamMode,
    updateEnableAprilTagDetector,
    updateAprilTagDetectorMode,
    resetToDefaults
  }
})

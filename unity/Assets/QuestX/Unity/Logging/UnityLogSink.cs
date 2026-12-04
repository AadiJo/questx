using UnityEngine;

namespace QuestX.Utils
{
    /// <summary>
    /// Writes flushed <see cref="QueuedLogger"/> entries to Unity's console. Installed once from
    /// <c>QuestX.Awake</c> via <c>QueuedLogger.Initialize(UnityLogSink.Write)</c>.
    /// </summary>
    public static class UnityLogSink
    {
        /// <summary>
        /// Writes one entry with the Debug method that matches its level.
        /// </summary>
        public static void Write(QueuedLogger.LogEntry entry)
        {
            switch (entry.Level)
            {
                case QueuedLogger.LogLevel.WARNING:
                    Debug.LogWarning(entry.ToString());
                    break;
                case QueuedLogger.LogLevel.ERROR:
                    // Log the custom message with prefix and count, then the exception with its stack
                    Debug.LogError(entry.ToString());
                    if (entry.Exception != null)
                    {
                        Debug.LogException(entry.Exception);
                    }
                    break;
                default:
                    Debug.Log(entry.ToString());
                    break;
            }
        }
    }
}

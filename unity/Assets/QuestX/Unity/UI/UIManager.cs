using System;
using QuestX.Config;
using QuestX.Core;
using QuestX.Network;
using QuestX.QuestX.Geometry;
using QuestX.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestX.UI
{
    /// <summary>
    /// Interface for UI management.
    /// </summary>
    public interface IUIManager
    {
        /// <summary>
        /// Updates the position and rotation text in the UI.
        /// </summary>
        void UpdatePositionText(Pose3d pose);
    }

    /// <summary>
    /// Manages UI elements and user interactions for the QuestX application.
    /// </summary>
    public class UIManager : IUIManager
    {
        #region Fields
        /// <summary>
        /// Settings, for the team number and auto start
        /// </summary>
        private readonly SettingsStore settings;

        /// <summary>
        /// Reference to NetworkTables connection
        /// </summary>
        private readonly INetworkTableConnection networkTableConnection;

        /// <summary>
        /// Input field for team number entry
        /// </summary>
        private readonly TMP_InputField teamInput;

        /// <summary>
        /// Checkbox for auto start on boot
        /// </summary>
        private readonly Toggle autoStartToggle;

        /// <summary>
        /// IP address text
        /// </summary>
        private readonly TMP_Text ipAddressText;

        /// <summary>
        /// Connection state text
        /// </summary>
        private readonly TMP_Text conStateText;

        /// <summary>
        /// X position text
        /// </summary>
        private readonly TMP_Text posXText;

        /// <summary>
        /// Y position text
        /// </summary>
        private readonly TMP_Text posYText;

        /// <summary>
        /// Z position text
        /// </summary>
        private readonly TMP_Text posZText;

        /// <summary>
        /// X rotation text
        /// </summary>
        private readonly TMP_Text xRotText;

        /// <summary>
        /// Y rotation text
        /// </summary>
        private readonly TMP_Text yRotText;

        /// <summary>
        /// Z rotation text
        /// </summary>
        private readonly TMP_Text zRotText;

        /// <summary>
        /// Button to update team number
        /// </summary>
        private Button teamUpdateButton;

        /// <summary>
        /// Current team number
        /// </summary>
        private int teamNumber;

        /// <summary>
        /// Current auto start value
        /// </summary>
        private bool autoStartValue;
        #endregion

        /// <summary>
        /// Initializes the UI manager with required UI components.
        /// </summary>
        /// <param name="settings">Settings, for the team number and auto start</param>
        /// <param name="networkTableConnection">Network connection reference for updating state</param>
        /// <param name="teamInput">Input field for team number</param>
        /// <param name="ipAddressText">Text for IP address display</param>
        /// <param name="conStateText">Text for connection state display</param>
        /// <param name="posXText">Text for X coordinate of Quest position</param>
        /// <param name="posYText">Text for Y coordinate of Quest position</param>
        /// <param name="posZText">Text for Z coordinate of Quest position</param>
        /// <param name="xRotText">Text for X rotation of Quest position</param>
        /// <param name="yRotText">Text for Y rotation of Quest position</param>
        /// <param name="zRotText">Text for Z rotation of Quest position</param>
        /// <param name="teamUpdateButton">Button for updating team number</param>
        /// <param name="autoStartToggle">Button for turning auto start on/off</param>
        public UIManager(
            SettingsStore settings,
            INetworkTableConnection networkTableConnection,
            TMP_InputField teamInput,
            TMP_Text ipAddressText,
            TMP_Text conStateText,
            TMP_Text posXText,
            TMP_Text posYText,
            TMP_Text posZText,
            TMP_Text xRotText,
            TMP_Text yRotText,
            TMP_Text zRotText,
            Button teamUpdateButton,
            Toggle autoStartToggle
        )
        {
            this.settings = settings;
            this.networkTableConnection = networkTableConnection;
            this.teamInput = teamInput;
            this.ipAddressText = ipAddressText;
            this.conStateText = conStateText;
            this.posXText = posXText;
            this.posYText = posYText;
            this.posZText = posZText;
            this.xRotText = xRotText;
            this.yRotText = yRotText;
            this.zRotText = zRotText;
            this.teamUpdateButton = teamUpdateButton;
            this.autoStartToggle = autoStartToggle;

            teamUpdateButton.onClick.AddListener(SetTeamNumberFromUIAsync);
            autoStartToggle.onValueChanged.AddListener(SetAutoStartValueFromUIAsync);

            settings.Changed += OnSettingsChanged;

            // Attach local methods to network table event methods
            networkTableConnection.OnConnect += OnConnect;
            networkTableConnection.OnDisconnect += OnDisconnect;
            networkTableConnection.OnIpAddressChanged += OnIpAddressChanged;
        }

        #region Event Subscribers

        // SettingsStore
        private void OnSettingsChanged(Settings old, Settings now)
        {
            if (old?.Robot != now.Robot)
            {
                // An IP override shows team -1, as the setting is stored.
                OnTeamNumberChanged(
                    now.Robot is RobotTarget.Team team
                        ? team.Number
                        : QuestXConstants.Network.TEAM_NUMBER_DISABLED
                );
            }
            if (old?.AutoStartOnBoot != now.AutoStartOnBoot)
            {
                OnEnableAutoStartOnBootChanged(now.AutoStartOnBoot);
            }
        }

        /// <summary>
        /// Sets the input box placeholder text with the current team number.
        /// </summary>
        /// <param name="teamNumber">The team number to display</param>
        private void OnTeamNumberChanged(int teamNumber)
        {
            this.teamNumber = teamNumber;
            teamInput.text = "";
            var placeholderText = teamInput.placeholder as TextMeshProUGUI;
            if (placeholderText != null)
            {
                placeholderText.text = teamNumber.ToString();
            }
        }

        /// <summary>
        /// Updates the auto start toggle to match the config value.
        /// </summary>
        /// <param name="newValue">The new auto start setting</param>
        private void OnEnableAutoStartOnBootChanged(bool newValue)
        {
            autoStartToggle.isOn = newValue;
        }

        // NetworkTableConnection
        /// <summary>
        /// Updates IP address display and color based on validity.
        /// </summary>
        /// <param name="newIp">The new IP address</param>
        private void OnIpAddressChanged(string newIp)
        {
            if (ipAddressText is not TextMeshProUGUI ipText)
                return;
            if (newIp == "127.0.0.1")
            {
                ipText.text = "No Adapter Found";
                ipText.color = Color.red;
            }
            else
            {
                ipText.text = newIp;
                ipText.color = Color.green;
            }
        }

        /// <summary>
        /// Updates connection state display to show connected status.
        /// </summary>
        private void OnConnect()
        {
            if (conStateText is not TextMeshProUGUI conText)
                return;

            conText.text = "Connected to NT4";
            conText.color = Color.green;
        }

        /// <summary>
        /// Updates connection state display to show disconnected status with appropriate warnings.
        /// </summary>
        private void OnDisconnect()
        {
            if (conStateText is not TextMeshProUGUI conText)
                return;

            if (teamNumber == QuestXConstants.Network.DEFAULT_TEAM_NUMBER)
            {
                conText.text = "Warning! Default Team Number still set! Trying to connect!";
                conText.color = Color.red;
            }
            else if (networkTableConnection.IsReadyToConnect)
            {
                conText.text = "Trying to connect to NT4";
                conText.color = Color.yellow;
            }
        }
        #endregion

        #region Setters
        /// <summary>
        /// Updates the team number based on user input and saves to config
        /// </summary>
        private async void SetTeamNumberFromUIAsync()
        {
            QueuedLogger.Log("Updating Team Number from UI");
            teamNumber = int.Parse(teamInput.text);

            try
            {
                int team = teamNumber;
                await settings.UpdateAsync(s => s with { Robot = new RobotTarget.Team(team) });
            }
            catch (SettingsRejected e)
            {
                QueuedLogger.LogError(e.Message);
            }
            catch (Exception e)
            {
                QueuedLogger.LogException(e);
            }
        }

        /// <summary>
        /// Updates the auto start setting based on toggle value and saves to config.
        /// </summary>
        /// <param name="newValue">The new auto start value</param>
        private async void SetAutoStartValueFromUIAsync(bool newValue)
        {
            QueuedLogger.Log("Updating Auto Start Value from UI");
            autoStartValue = newValue;

            try
            {
                bool autoStart = autoStartValue;
                await settings.UpdateAsync(s => s with { AutoStartOnBoot = autoStart });
            }
            catch (Exception e)
            {
                QueuedLogger.LogException(e);
            }
        }
        #endregion

        #region Periodic

        /// <summary>
        /// Updates the position and rotation text displays with current values.
        /// </summary>
        /// <param name="pose">Current position estimate</param>
        public void UpdatePositionText(Pose3d pose)
        {
            // The first slow-update can run before tracking has produced a pose.
            // The UI is optional, so leave its placeholders untouched until one exists.
            if (pose is null)
                return;

            TextMeshProUGUI xText = posXText as TextMeshProUGUI;
            TextMeshProUGUI yText = posYText as TextMeshProUGUI;
            TextMeshProUGUI zText = posZText as TextMeshProUGUI;
            TextMeshProUGUI xRotText = this.xRotText as TextMeshProUGUI;
            TextMeshProUGUI yRotText = this.yRotText as TextMeshProUGUI;
            TextMeshProUGUI zRotText = this.zRotText as TextMeshProUGUI;
            if (
                xText is null
                || yText is null
                || zText is null
                || xRotText is null
                || yRotText is null
                || zRotText is null
            )
                return;

            xText.text = $"{pose.X:0.00} M";
            yText.text = $"{pose.Y:0.00} M";
            zText.text = $"{pose.Z:0.00} M";

            xRotText.text = $"{(pose.Rotation.X * (180 / 3.14159)):0.00}°";
            yRotText.text = $"{(pose.Rotation.Y * (180 / 3.14159)):0.00}°";
            zRotText.text = $"{(pose.Rotation.Z * (180 / 3.14159)):0.00}°";
        }
        #endregion
    }
}

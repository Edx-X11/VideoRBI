using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;

namespace RBI
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LocalControlsSlim : UdonSharpBehaviour
    {
        public RBIVideoPlayer videoPlayer;
        [Obsolete("AudioManager will be taken from the bound video player instead")]
        public AudioManager audioManager;
        public ControlColorProfile colorProfile;

        public GameObject muteToggleOn;
        public GameObject muteToggleOff;
        public Slider volumeSlider;

        Color normalColor = new Color(0.945f, 0.875f, 0.890f, 0.85f);
        Color disabledColor = new Color(0.620f, 0.549f, 0.600f, 0.45f);
        Color activeColor = new Color(0.906f, 0.639f, 0.678f, 0.9f);
        Color attentionColor = new Color(0.925f, 0.478f, 0.596f, 0.75f);

        bool initialized = false;

        void Start()
        {
            _PopulateMissingReferences();

            if (Utilities.IsValid(colorProfile))
            {
                normalColor = colorProfile.normalColor;
                disabledColor = colorProfile.disabledColor;
                activeColor = colorProfile.activeColor;
                attentionColor = colorProfile.attentionColor;
            }

            if (gameObject.activeInHierarchy)
                _RegisterVideoListeners();

            initialized = true;
        }

        private void OnEnable()
        {
            if (!initialized)
                return;

            _RegisterVideoListeners();
        }

        private void OnDisable()
        {
            _UnregisterVideoListeners();
        }

        public void _BindVideoPlayer(RBIVideoPlayer videoPlayer)
        {
            _UnregisterVideoListeners();

            this.videoPlayer = videoPlayer;

            if (gameObject.activeInHierarchy)
                _RegisterVideoListeners();
        }

        void _RegisterVideoListeners()
        {
            if (videoPlayer)
            {
                videoPlayer._Register(RBIVideoPlayer.EVENT_BIND_AUDIOMANAGER, this, nameof(_InternalOnBindAudioManager));
                videoPlayer._Register(RBIVideoPlayer.EVENT_UNBIND_AUDIOMANAGER, this, nameof(_InternalOnUnbindAudioManager));

                _RegisterAudioManagerListeners();
            }
        }

        void _UnregisterVideoListeners()
        {
            if (videoPlayer)
            {
                videoPlayer._Unregister(RBIVideoPlayer.EVENT_BIND_AUDIOMANAGER, this, nameof(_InternalOnBindAudioManager));
                videoPlayer._Unregister(RBIVideoPlayer.EVENT_UNBIND_AUDIOMANAGER, this, nameof(_InternalOnUnbindAudioManager));

                _UnregisterAudioManagerListeners();
            }
        }

        public void _InternalOnUnbindAudioManager()
        {
            _UnregisterAudioManagerListeners();
        }

        public void _InternalOnBindAudioManager()
        {
            if (gameObject.activeInHierarchy)
                _RegisterAudioManagerListeners();
        }

        void _RegisterAudioManagerListeners()
        {
            if (!videoPlayer)
                return;

            AudioManager manager = videoPlayer.AudioManager;
            if (manager)
            {
                manager._Register(AudioManager.EVENT_MASTER_VOLUME_UPDATE, this, nameof(_InternalOnMasterVolumeUpdate));
                manager._Register(AudioManager.EVENT_MASTER_MUTE_UPDATE, this, nameof(_InternalOnMasterMuteUpdate));

                _InternalOnMasterVolumeUpdate();
                _InternalOnMasterMuteUpdate();
            }
        }

        void _UnregisterAudioManagerListeners()
        {
            if (!videoPlayer)
                return;

            AudioManager manager = videoPlayer.AudioManager;
            if (manager)
            {
                manager._Unregister(AudioManager.EVENT_MASTER_VOLUME_UPDATE, this, nameof(_InternalOnMasterVolumeUpdate));
                manager._Unregister(AudioManager.EVENT_MASTER_MUTE_UPDATE, this, nameof(_InternalOnMasterMuteUpdate));
            }
        }

        public void _InternalOnMasterVolumeUpdate()
        {
            if (volumeSlider)
                volumeSlider.SetValueWithoutNotify(videoPlayer.AudioManager.masterVolume);
        }

        public void _InternalOnMasterMuteUpdate()
        {
            AudioManager manager = videoPlayer.AudioManager;
            _SetActive(muteToggleOn, manager.masterMute);
            _SetActive(muteToggleOff, !manager.masterMute);
        }

        public void _Resync()
        {
            if (Utilities.IsValid(videoPlayer))
                videoPlayer._Resync();
        }

        public void _ToggleVolumeMute()
        {
            if (!videoPlayer)
                return;

            AudioManager manager = videoPlayer.AudioManager;
            if (manager)
                manager._SetMasterMute(!manager.masterMute);
        }

        public void _UpdateVolumeSlider()
        {
            if (!videoPlayer)
                return;

            AudioManager manager = videoPlayer.AudioManager;
            if (manager && volumeSlider)
                manager._SetMasterVolume(volumeSlider.value);
        }

        void _SetActive(GameObject obj, bool active)
        {
            if (obj)
                obj.SetActive(active);
        }

        void _PopulateMissingReferences()
        {
            if (!Utilities.IsValid(volumeSlider))
                volumeSlider = (Slider)_FindComponent("ControlArea/VolumeGroup/Slider", typeof(Slider));
            if (!Utilities.IsValid(muteToggleOn))
                muteToggleOn = _FindGameObject("ControlArea/VolumeGroup/MuteButton/IconMuted");
            if (!Utilities.IsValid(muteToggleOff))
                muteToggleOff = _FindGameObject("ControlArea/VolumeGroup/MuteButton/IconVolume");
        }

        GameObject _FindGameObject(string path)
        {
            Transform t = transform.Find(path);
            if (!Utilities.IsValid(t))
                return null;

            return t.gameObject;
        }

        Component _FindComponent(string path, System.Type type)
        {
            Transform t = transform.Find(path);
            if (!Utilities.IsValid(t))
                return null;

            return t.GetComponent(type);
        }
    }
}

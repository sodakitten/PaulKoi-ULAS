using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace ULAS
{
  [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
  public class LocalAudioShieldManager : UdonSharpBehaviour
  {
    private const int ModeMutualRoom = 1;

    [Header("淡入淡出")]
    [Tooltip("默认淡入淡出时长。单个区域没有单独指定时使用这个值。")]
    [SerializeField, Range(0f, 10f), InspectorName("默认淡入淡出时长")] public float fadeDuration = 0.25f;

    [Header("不受隔音影响的音源")]
    [Tooltip("拖入这里的 AudioSource 不受任何 ULAS 隔音区影响，永远不会被本插件静音。适合 YamaPlayer 小平板、随身播放器等。")]
    [SerializeField, InspectorName("不受任何隔音区影响的音源")] public AudioSource[] alwaysAudibleAudioSources = new AudioSource[0];

    [Header("互相屏蔽总开关")]
    [Tooltip("关闭后，所有互相屏蔽房间区域都不会自动静音。")]
    [SerializeField, InspectorName("启用互相屏蔽")] public bool mutualShieldEnabled = true;

    [Tooltip("参与互相屏蔽的区域。菜单生成时会自动维护。")]
    [SerializeField, InspectorName("互相屏蔽区域")] public LocalAudioShieldZone[] mutualShieldZones = new LocalAudioShieldZone[0];

    [Tooltip("控制互相屏蔽总开关的按钮。菜单生成时会自动绑定。")]
    [SerializeField, InspectorName("总开关按钮")] public LocalAudioShieldButton mutualShieldButton;

    [Tooltip("所有控制互相屏蔽总开关的按钮。点击任意一个后，这个列表里的按钮都会同步文字和颜色。")]
    [SerializeField, InspectorName("总开关按钮列表")] public LocalAudioShieldButton[] mutualShieldButtons = new LocalAudioShieldButton[0];

    [Header("说话人隔离总开关")]
    [Tooltip("开启后，本地玩家在互相屏蔽房间内时，只听同房间玩家的语音。")]
    [SerializeField, InspectorName("启用说话人隔离")] public bool voiceIsolationEnabled = false;

    [Tooltip("控制说话人隔离的按钮。保留这个单按钮字段是为了兼容旧场景。")]
    [SerializeField, InspectorName("说话人隔离按钮")] public LocalAudioShieldButton voiceIsolationButton;

    [Tooltip("所有控制说话人隔离的按钮。点击任意一个后，这个列表里的按钮都会同步文字和颜色。")]
    [SerializeField, InspectorName("说话人隔离按钮列表")] public LocalAudioShieldButton[] voiceIsolationButtons = new LocalAudioShieldButton[0];

    [Header("说话人距离设置")]
    [Tooltip("被隔离说话人的远距离。0 表示对本地玩家静音。")]
    [SerializeField, InspectorName("隔离时远距离")] public float voiceMutedDistanceFar = 0f;

    [Tooltip("恢复说话人语音时使用的近距离默认值。VRChat 默认值通常为 0。")]
    [SerializeField, InspectorName("恢复近距离")] public float voiceDefaultDistanceNear = 0f;

    [Tooltip("恢复说话人语音时使用的远距离默认值。VRChat 默认值通常为 25。")]
    [SerializeField, InspectorName("恢复远距离")] public float voiceDefaultDistanceFar = 25f;

    [Tooltip("恢复说话人语音时使用的增益默认值。VRChat 默认值通常为 15。")]
    [SerializeField, InspectorName("恢复增益")] public float voiceDefaultGain = 15f;

    [Tooltip("恢复说话人语音时使用的空间半径默认值。VRChat 默认值通常为 0。")]
    [SerializeField, InspectorName("恢复空间半径")] public float voiceDefaultVolumetricRadius = 0f;

    [Tooltip("恢复说话人语音时使用的低通默认状态。VRChat 默认通常开启。")]
    [SerializeField, InspectorName("恢复低通")] public bool voiceDefaultLowpass = true;

    [Tooltip("定时刷新玩家语音隔离的间隔。数值越小，玩家移动房间时响应越快。")]
    [SerializeField, Range(0.05f, 2f), InspectorName("说话人刷新间隔")] public float voiceRefreshInterval = 0.25f;

    private AudioSource[] _sources = new AudioSource[0];
    private float[] _originalVolumes = new float[0];
    private bool[] _hasOriginalVolume = new bool[0];
    private int[] _muteCounts = new int[0];
    private bool[] _fading = new bool[0];
    private float[] _fadeStartVolumes = new float[0];
    private float[] _fadeTargetVolumes = new float[0];
    private float[] _fadeElapsed = new float[0];
    private float[] _fadeDurations = new float[0];
    private VRCPlayerApi[] _playerBuffer = new VRCPlayerApi[0];
    private VRCPlayerApi[] _voiceMutedPlayers = new VRCPlayerApi[0];
    private float _voiceRefreshElapsed;

    private void Start()
    {
      UpdateMutualShieldButton();
      UpdateVoiceIsolationButtons();
      RefreshMutualShieldZones();
      ApplyVoiceIsolation();
    }

    private void Update()
    {
      for (int i = 0; i < _sources.Length; i++)
      {
        AudioSource source = _sources[i];
        if (!Utilities.IsValid(source)) continue;

        if (_fading[i])
        {
          float duration = _fadeDurations[i];
          if (duration <= 0f)
          {
            FinishFade(i);
            continue;
          }

          _fadeElapsed[i] += Time.deltaTime;
          float t = Mathf.Clamp01(_fadeElapsed[i] / duration);
          float smoothT = t * t * (3f - 2f * t);
          source.volume = Mathf.Lerp(_fadeStartVolumes[i], _fadeTargetVolumes[i], smoothT);

          if (t >= 1f)
          {
            FinishFade(i);
          }
        }
        else if (_muteCounts[i] > 0 && source.volume > 0.0001f)
        {
          source.volume = 0f;
        }
      }

      _voiceRefreshElapsed += Time.deltaTime;
      if (_voiceRefreshElapsed >= Mathf.Max(0.05f, voiceRefreshInterval))
      {
        _voiceRefreshElapsed = 0f;
        ApplyVoiceIsolation();
      }
    }

    private void OnDisable()
    {
      RestoreAllAudioNow();
      RestoreAllTrackedPlayerVoices();
    }

    public override void OnPlayerJoined(VRCPlayerApi player)
    {
      ApplyVoiceIsolation();
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
      RemoveInvalidTrackedPlayerVoices();
      ApplyVoiceIsolation();
    }

    public void RequestMuteSources(AudioSource[] sources, float requestedFadeDuration)
    {
      if (sources == null) return;

      for (int i = 0; i < sources.Length; i++)
      {
        RequestMuteSource(sources[i], requestedFadeDuration);
      }
    }

    public void ReleaseMuteSources(AudioSource[] sources, float requestedFadeDuration)
    {
      if (sources == null) return;

      for (int i = 0; i < sources.Length; i++)
      {
        ReleaseMuteSource(sources[i], requestedFadeDuration);
      }
    }

    public void RequestMuteSource(AudioSource source, float requestedFadeDuration)
    {
      if (!Utilities.IsValid(source)) return;
      if (IsAlwaysAudible(source)) return;

      int index = FindSourceIndex(source);
      if (index < 0) index = AddSource(source);
      if (index < 0) return;

      if (_muteCounts[index] == 0 && !_hasOriginalVolume[index])
      {
        _originalVolumes[index] = source.volume;
        _hasOriginalVolume[index] = true;
      }

      _muteCounts[index]++;
      if (_muteCounts[index] == 1)
      {
        StartFade(index, 0f, ResolveFadeDuration(requestedFadeDuration));
      }
    }

    public void ReleaseMuteSource(AudioSource source, float requestedFadeDuration)
    {
      if (!Utilities.IsValid(source)) return;

      int index = FindSourceIndex(source);
      if (index < 0) return;
      if (_muteCounts[index] <= 0) return;

      _muteCounts[index]--;
      if (_muteCounts[index] > 0) return;

      _muteCounts[index] = 0;
      float targetVolume = _hasOriginalVolume[index] ? _originalVolumes[index] : source.volume;
      StartFade(index, targetVolume, ResolveFadeDuration(requestedFadeDuration));
    }

    public bool IsAlwaysAudible(AudioSource source)
    {
      if (!Utilities.IsValid(source)) return true;
      if (alwaysAudibleAudioSources == null) return false;

      for (int i = 0; i < alwaysAudibleAudioSources.Length; i++)
      {
        if (alwaysAudibleAudioSources[i] == source) return true;
      }

      return false;
    }

    public bool IsMutualShieldEnabled()
    {
      return mutualShieldEnabled;
    }

    public bool IsVoiceIsolationEnabled()
    {
      return voiceIsolationEnabled;
    }

    public void RegisterMutualShieldButton(LocalAudioShieldButton button)
    {
      if (!Utilities.IsValid(button)) return;

      if (mutualShieldButtons == null)
      {
        mutualShieldButtons = new LocalAudioShieldButton[0];
      }

      for (int i = 0; i < mutualShieldButtons.Length; i++)
      {
        if (mutualShieldButtons[i] == button) return;
      }

      int oldLength = mutualShieldButtons.Length;
      LocalAudioShieldButton[] nextButtons = new LocalAudioShieldButton[oldLength + 1];
      for (int i = 0; i < oldLength; i++)
      {
        nextButtons[i] = mutualShieldButtons[i];
      }

      nextButtons[oldLength] = button;
      mutualShieldButtons = nextButtons;
    }

    public void RegisterVoiceIsolationButton(LocalAudioShieldButton button)
    {
      if (!Utilities.IsValid(button)) return;

      if (voiceIsolationButtons == null)
      {
        voiceIsolationButtons = new LocalAudioShieldButton[0];
      }

      for (int i = 0; i < voiceIsolationButtons.Length; i++)
      {
        if (voiceIsolationButtons[i] == button) return;
      }

      int oldLength = voiceIsolationButtons.Length;
      LocalAudioShieldButton[] nextButtons = new LocalAudioShieldButton[oldLength + 1];
      for (int i = 0; i < oldLength; i++)
      {
        nextButtons[i] = voiceIsolationButtons[i];
      }

      nextButtons[oldLength] = button;
      voiceIsolationButtons = nextButtons;
    }

    public void ToggleMutualShield()
    {
      SetMutualShieldEnabled(!mutualShieldEnabled);
    }

    public void EnableMutualShield()
    {
      SetMutualShieldEnabled(true);
    }

    public void DisableMutualShield()
    {
      SetMutualShieldEnabled(false);
    }

    public void SetMutualShieldEnabled(bool enabled)
    {
      mutualShieldEnabled = enabled;
      RefreshMutualShieldZones();
      UpdateMutualShieldButton();
    }

    public void ToggleVoiceIsolation()
    {
      SetVoiceIsolationEnabled(!voiceIsolationEnabled);
    }

    public void EnableVoiceIsolation()
    {
      SetVoiceIsolationEnabled(true);
    }

    public void DisableVoiceIsolation()
    {
      SetVoiceIsolationEnabled(false);
    }

    public void SetVoiceIsolationEnabled(bool enabled)
    {
      voiceIsolationEnabled = enabled;
      ApplyVoiceIsolation();
      UpdateVoiceIsolationButtons();
    }

    public void RefreshMutualShieldZones()
    {
      if (mutualShieldZones == null) return;

      for (int i = 0; i < mutualShieldZones.Length; i++)
      {
        LocalAudioShieldZone zone = mutualShieldZones[i];
        if (Utilities.IsValid(zone))
        {
          zone.RefreshMutualShield();
        }
      }
    }

    public void ApplyVoiceIsolation()
    {
      if (!voiceIsolationEnabled)
      {
        RestoreAllTrackedPlayerVoices();
        return;
      }

      VRCPlayerApi localPlayer = Networking.LocalPlayer;
      if (!Utilities.IsValid(localPlayer)) return;

      int playerCount = VRCPlayerApi.GetPlayerCount();
      EnsurePlayerBuffer(playerCount);
      VRCPlayerApi.GetPlayers(_playerBuffer);

      bool localPlayerInsideRoom = IsPlayerInsideAnyMutualRoom(localPlayer);
      for (int i = 0; i < playerCount; i++)
      {
        VRCPlayerApi player = _playerBuffer[i];
        if (!Utilities.IsValid(player) || player.isLocal) continue;

        bool playerInsideRoom = IsPlayerInsideAnyMutualRoom(player);
        bool shouldMute = localPlayerInsideRoom ? !IsPlayerInsideSameLocalRoom(player) : playerInsideRoom;
        if (shouldMute)
        {
          MuteTrackedPlayerVoice(player);
        }
        else
        {
          RestoreTrackedPlayerVoice(player);
        }
      }

      RemoveInvalidTrackedPlayerVoices();
    }

    private void UpdateMutualShieldButton()
    {
      if (mutualShieldButtons != null)
      {
        for (int i = 0; i < mutualShieldButtons.Length; i++)
        {
          LocalAudioShieldButton button = mutualShieldButtons[i];
          if (Utilities.IsValid(button))
          {
            button.SetMasterState(mutualShieldEnabled);
          }
        }
      }

      if (Utilities.IsValid(mutualShieldButton))
      {
        mutualShieldButton.SetMasterState(mutualShieldEnabled);
      }
    }

    private void UpdateVoiceIsolationButtons()
    {
      if (voiceIsolationButtons != null)
      {
        for (int i = 0; i < voiceIsolationButtons.Length; i++)
        {
          LocalAudioShieldButton button = voiceIsolationButtons[i];
          if (Utilities.IsValid(button))
          {
            button.SetMasterState(voiceIsolationEnabled);
          }
        }
      }

      if (Utilities.IsValid(voiceIsolationButton))
      {
        voiceIsolationButton.SetMasterState(voiceIsolationEnabled);
      }
    }

    public void RestoreAllAudioNow()
    {
      for (int i = 0; i < _sources.Length; i++)
      {
        AudioSource source = _sources[i];
        if (Utilities.IsValid(source) && _hasOriginalVolume[i])
        {
          source.volume = _originalVolumes[i];
        }

        _muteCounts[i] = 0;
        _fading[i] = false;
        _hasOriginalVolume[i] = false;
      }
    }

    private void EnsurePlayerBuffer(int playerCount)
    {
      if (playerCount < 0) playerCount = 0;
      if (_playerBuffer != null && _playerBuffer.Length >= playerCount) return;

      _playerBuffer = new VRCPlayerApi[playerCount];
    }

    private bool IsPlayerInsideAnyMutualRoom(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || mutualShieldZones == null) return false;

      for (int i = 0; i < mutualShieldZones.Length; i++)
      {
        LocalAudioShieldZone zone = mutualShieldZones[i];
        if (!Utilities.IsValid(zone)) continue;
        if (zone.activationMode != ModeMutualRoom) continue;
        if (zone.ContainsPlayer(player)) return true;
      }

      return false;
    }

    private bool IsPlayerInsideSameLocalRoom(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || mutualShieldZones == null) return false;

      VRCPlayerApi localPlayer = Networking.LocalPlayer;
      if (!Utilities.IsValid(localPlayer)) return false;

      for (int i = 0; i < mutualShieldZones.Length; i++)
      {
        LocalAudioShieldZone zone = mutualShieldZones[i];
        if (!Utilities.IsValid(zone)) continue;
        if (zone.activationMode != ModeMutualRoom) continue;
        if (!zone.ContainsPlayer(localPlayer)) continue;
        if (zone.ContainsPlayer(player)) return true;
      }

      return false;
    }

    private void MuteTrackedPlayerVoice(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || player.isLocal) return;

      if (!ContainsTrackedPlayerVoice(player))
      {
        AddTrackedPlayerVoice(player);
      }

      player.SetVoiceDistanceNear(0f);
      player.SetVoiceDistanceFar(Mathf.Max(0f, voiceMutedDistanceFar));
    }

    private void RestoreTrackedPlayerVoice(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || player.isLocal) return;
      if (!ContainsTrackedPlayerVoice(player)) return;

      RestorePlayerVoiceDefaults(player);
      RemoveTrackedPlayerVoice(player);
    }

    private void RestoreAllTrackedPlayerVoices()
    {
      if (_voiceMutedPlayers == null)
      {
        _voiceMutedPlayers = new VRCPlayerApi[0];
        return;
      }

      for (int i = 0; i < _voiceMutedPlayers.Length; i++)
      {
        VRCPlayerApi player = _voiceMutedPlayers[i];
        if (Utilities.IsValid(player) && !player.isLocal)
        {
          RestorePlayerVoiceDefaults(player);
        }
      }

      _voiceMutedPlayers = new VRCPlayerApi[0];
    }

    private void RestorePlayerVoiceDefaults(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || player.isLocal) return;

      player.SetVoiceDistanceNear(Mathf.Max(0f, voiceDefaultDistanceNear));
      player.SetVoiceDistanceFar(Mathf.Max(0f, voiceDefaultDistanceFar));
      player.SetVoiceGain(Mathf.Max(0f, voiceDefaultGain));
      player.SetVoiceVolumetricRadius(Mathf.Max(0f, voiceDefaultVolumetricRadius));
      player.SetVoiceLowpass(voiceDefaultLowpass);
    }

    private bool ContainsTrackedPlayerVoice(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || _voiceMutedPlayers == null) return false;

      for (int i = 0; i < _voiceMutedPlayers.Length; i++)
      {
        if (_voiceMutedPlayers[i] == player) return true;
      }

      return false;
    }

    private void AddTrackedPlayerVoice(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player)) return;
      if (_voiceMutedPlayers == null) _voiceMutedPlayers = new VRCPlayerApi[0];

      int oldLength = _voiceMutedPlayers.Length;
      VRCPlayerApi[] nextPlayers = new VRCPlayerApi[oldLength + 1];
      for (int i = 0; i < oldLength; i++)
      {
        nextPlayers[i] = _voiceMutedPlayers[i];
      }

      nextPlayers[oldLength] = player;
      _voiceMutedPlayers = nextPlayers;
    }

    private void RemoveTrackedPlayerVoice(VRCPlayerApi player)
    {
      if (_voiceMutedPlayers == null || _voiceMutedPlayers.Length == 0) return;

      int count = 0;
      for (int i = 0; i < _voiceMutedPlayers.Length; i++)
      {
        VRCPlayerApi trackedPlayer = _voiceMutedPlayers[i];
        if (trackedPlayer == player) continue;
        if (!Utilities.IsValid(trackedPlayer)) continue;
        count++;
      }

      VRCPlayerApi[] nextPlayers = new VRCPlayerApi[count];
      int nextIndex = 0;
      for (int i = 0; i < _voiceMutedPlayers.Length; i++)
      {
        VRCPlayerApi trackedPlayer = _voiceMutedPlayers[i];
        if (trackedPlayer == player) continue;
        if (!Utilities.IsValid(trackedPlayer)) continue;
        nextPlayers[nextIndex] = trackedPlayer;
        nextIndex++;
      }

      _voiceMutedPlayers = nextPlayers;
    }

    private void RemoveInvalidTrackedPlayerVoices()
    {
      if (_voiceMutedPlayers == null || _voiceMutedPlayers.Length == 0) return;

      int count = 0;
      for (int i = 0; i < _voiceMutedPlayers.Length; i++)
      {
        if (Utilities.IsValid(_voiceMutedPlayers[i])) count++;
      }

      VRCPlayerApi[] nextPlayers = new VRCPlayerApi[count];
      int nextIndex = 0;
      for (int i = 0; i < _voiceMutedPlayers.Length; i++)
      {
        VRCPlayerApi player = _voiceMutedPlayers[i];
        if (!Utilities.IsValid(player)) continue;
        nextPlayers[nextIndex] = player;
        nextIndex++;
      }

      _voiceMutedPlayers = nextPlayers;
    }

    private float ResolveFadeDuration(float requestedFadeDuration)
    {
      if (requestedFadeDuration >= 0f) return requestedFadeDuration;
      return Mathf.Max(0f, fadeDuration);
    }

    private int FindSourceIndex(AudioSource source)
    {
      for (int i = 0; i < _sources.Length; i++)
      {
        if (_sources[i] == source) return i;
      }

      return -1;
    }

    private int AddSource(AudioSource source)
    {
      if (!Utilities.IsValid(source)) return -1;

      int oldLength = _sources.Length;
      int newLength = oldLength + 1;

      AudioSource[] nextSources = new AudioSource[newLength];
      float[] nextOriginalVolumes = new float[newLength];
      bool[] nextHasOriginalVolume = new bool[newLength];
      int[] nextMuteCounts = new int[newLength];
      bool[] nextFading = new bool[newLength];
      float[] nextFadeStartVolumes = new float[newLength];
      float[] nextFadeTargetVolumes = new float[newLength];
      float[] nextFadeElapsed = new float[newLength];
      float[] nextFadeDurations = new float[newLength];

      for (int i = 0; i < oldLength; i++)
      {
        nextSources[i] = _sources[i];
        nextOriginalVolumes[i] = _originalVolumes[i];
        nextHasOriginalVolume[i] = _hasOriginalVolume[i];
        nextMuteCounts[i] = _muteCounts[i];
        nextFading[i] = _fading[i];
        nextFadeStartVolumes[i] = _fadeStartVolumes[i];
        nextFadeTargetVolumes[i] = _fadeTargetVolumes[i];
        nextFadeElapsed[i] = _fadeElapsed[i];
        nextFadeDurations[i] = _fadeDurations[i];
      }

      nextSources[oldLength] = source;
      nextOriginalVolumes[oldLength] = source.volume;
      nextHasOriginalVolume[oldLength] = false;
      nextMuteCounts[oldLength] = 0;
      nextFading[oldLength] = false;
      nextFadeStartVolumes[oldLength] = source.volume;
      nextFadeTargetVolumes[oldLength] = source.volume;
      nextFadeElapsed[oldLength] = 0f;
      nextFadeDurations[oldLength] = 0f;

      _sources = nextSources;
      _originalVolumes = nextOriginalVolumes;
      _hasOriginalVolume = nextHasOriginalVolume;
      _muteCounts = nextMuteCounts;
      _fading = nextFading;
      _fadeStartVolumes = nextFadeStartVolumes;
      _fadeTargetVolumes = nextFadeTargetVolumes;
      _fadeElapsed = nextFadeElapsed;
      _fadeDurations = nextFadeDurations;

      return oldLength;
    }

    private void StartFade(int index, float targetVolume, float duration)
    {
      AudioSource source = _sources[index];
      if (!Utilities.IsValid(source)) return;

      targetVolume = Mathf.Max(0f, targetVolume);
      duration = Mathf.Max(0f, duration);

      _fadeStartVolumes[index] = source.volume;
      _fadeTargetVolumes[index] = targetVolume;
      _fadeElapsed[index] = 0f;
      _fadeDurations[index] = duration;

      if (duration <= 0f)
      {
        FinishFade(index);
        return;
      }

      _fading[index] = true;
    }

    private void FinishFade(int index)
    {
      AudioSource source = _sources[index];
      if (Utilities.IsValid(source))
      {
        source.volume = _fadeTargetVolumes[index];
      }

      _fading[index] = false;
      _fadeElapsed[index] = _fadeDurations[index];

      if (_muteCounts[index] <= 0)
      {
        _hasOriginalVolume[index] = false;
      }
    }
  }
}

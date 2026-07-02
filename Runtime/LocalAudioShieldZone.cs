using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace ULAS
{
  [RequireComponent(typeof(BoxCollider))]
  [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
  public class LocalAudioShieldZone : UdonSharpBehaviour
  {
    private const int ModeManualPersistent = 0;
    private const int ModeMutualRoom = 1;

    [Header("管理器")]
    [Tooltip("负责处理本地静音、恢复音量和多个隔音区叠加计数。")]
    [SerializeField, InspectorName("隔音管理器")] public LocalAudioShieldManager manager;

    [Header("要屏蔽的声音")]
    [Tooltip("手动模式：开启时静音这些音源。互相屏蔽模式：这些是本房间自己的音源。")]
    [SerializeField, InspectorName("本区域音源")] public AudioSource[] blockedAudioSources = new AudioSource[0];

    [Tooltip("互相屏蔽模式使用。玩家在本区域内时，会屏蔽这些区域的音源。")]
    [SerializeField, InspectorName("屏蔽区域")] public LocalAudioShieldZone[] blockedZones = new LocalAudioShieldZone[0];

    [Header("工作模式")]
    [Tooltip("0 = 手动永续开关：按钮切换，离开区域不改变状态。1 = 互相屏蔽房间：在本区域内屏蔽“屏蔽区域”，离开本区域后屏蔽本区域音源。")]
    [SerializeField, Range(0, 1), InspectorName("模式（0手动 1互相屏蔽）")] public int activationMode = 0;

    [Tooltip("仅手动永续开关模式使用。开启后，世界启动时这个隔音区默认就是开启状态。")]
    [SerializeField, InspectorName("启动时默认开启")] public bool defaultEnabled = false;

    [Header("离开区域时")]
    [Tooltip("开启后，玩家离开 Trigger 时会自动关闭本隔音区；如果没有其他区域仍在屏蔽同一音源，则恢复原始音量。")]
    [SerializeField, InspectorName("离开后自动关闭隔音")] public bool autoDisableOnExit = true;

    [Tooltip("开启后，只有本地玩家在区域内时按钮才可用，区域外点击会被忽略。")]
    [SerializeField, InspectorName("必须在区域内才能切换")] public bool requirePlayerInsideToToggle = true;

    [Header("淡入淡出")]
    [Tooltip("本区域开启或关闭隔音时的音量过渡时间。0 表示立即切换。")]
    [SerializeField, Range(0f, 10f), InspectorName("淡入淡出时长")] public float fadeDuration = 0.25f;

    [Header("按钮")]
    [Tooltip("控制这个隔音区开关的按钮脚本。菜单生成时会自动绑定。")]
    [SerializeField, InspectorName("隔音按钮")] public LocalAudioShieldButton shieldButton;

    private bool _localPlayerInside;
    private bool _shieldEnabled;
    private AudioSource[] _resolvedAudioSources = new AudioSource[0];
    private AudioSource[] _activeRequestedAudioSources = new AudioSource[0];

    private void Start()
    {
      BoxCollider boxCollider = (BoxCollider)GetComponent(typeof(BoxCollider));
      if (Utilities.IsValid(boxCollider)) boxCollider.isTrigger = true;

      ResolveButton();
      RefreshBlockedAudioSources();
      if (IsMutualRoomMode())
      {
        RefreshMutualShield();
        UpdateButtonState();
        return;
      }

      if (IsManualMode() && defaultEnabled)
      {
        SetShieldEnabled(true);
        return;
      }

      UpdateButtonState();
    }

    private void OnDisable()
    {
      if (_shieldEnabled)
      {
        ReleaseActiveMuteRequests();
        _shieldEnabled = false;
      }

      _localPlayerInside = false;
      UpdateButtonState();
      if (Utilities.IsValid(manager)) manager.ApplyVoiceIsolation();
    }

    public override void OnPlayerTriggerEnter(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || !player.isLocal) return;

      _localPlayerInside = true;
      if (IsMutualRoomMode())
      {
        RefreshAllMutualZones();
      }
      else
      {
        UpdateButtonState();
      }
    }

    public override void OnPlayerTriggerExit(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player) || !player.isLocal) return;

      _localPlayerInside = false;
      if (IsMutualRoomMode())
      {
        RefreshAllMutualZones();
      }
      else if (autoDisableOnExit)
      {
        SetShieldEnabled(false);
      }
      else
      {
        UpdateButtonState();
      }
    }

    public void Toggle()
    {
      if (IsMutualRoomMode())
      {
        UpdateButtonState();
        return;
      }

      if (requirePlayerInsideToToggle && !_localPlayerInside)
      {
        UpdateButtonState();
        return;
      }

      SetShieldEnabled(!_shieldEnabled);
    }

    public void EnableShield()
    {
      SetShieldEnabled(true);
    }

    public void DisableShield()
    {
      SetShieldEnabled(false);
    }

    public void RefreshBlockedAudioSources()
    {
      _resolvedAudioSources = new AudioSource[0];
      AddUniqueResolvedSources(blockedAudioSources);
    }

    public bool IsShieldEnabled()
    {
      return _shieldEnabled;
    }

    public bool IsLocalPlayerInside()
    {
      return _localPlayerInside;
    }

    public bool ContainsPlayer(VRCPlayerApi player)
    {
      if (!Utilities.IsValid(player)) return false;

      BoxCollider boxCollider = (BoxCollider)GetComponent(typeof(BoxCollider));
      if (!Utilities.IsValid(boxCollider) || !boxCollider.enabled) return false;

      Vector3 localPoint = boxCollider.transform.InverseTransformPoint(player.GetPosition()) - boxCollider.center;
      Vector3 halfSize = boxCollider.size * 0.5f;

      return Mathf.Abs(localPoint.x) <= halfSize.x
        && Mathf.Abs(localPoint.y) <= halfSize.y
        && Mathf.Abs(localPoint.z) <= halfSize.z;
    }

    public AudioSource[] GetRoomAudioSources()
    {
      RefreshBlockedAudioSources();
      return _resolvedAudioSources;
    }

    public void RefreshMutualShield()
    {
      if (!IsMutualRoomMode()) return;

      if (!Utilities.IsValid(manager) || !manager.IsMutualShieldEnabled())
      {
        ReleaseActiveMuteRequests();
        _shieldEnabled = false;
        UpdateButtonState();
        return;
      }

      AudioSource[] sourcesToMute = new AudioSource[0];
      if (_localPlayerInside)
      {
        sourcesToMute = CollectBlockedZoneSources();
      }
      else
      {
        RefreshBlockedAudioSources();
        sourcesToMute = CopyAudioSources(_resolvedAudioSources);
      }

      if (IsSameSourceSet(_activeRequestedAudioSources, sourcesToMute))
      {
        _shieldEnabled = _activeRequestedAudioSources.Length > 0;
        UpdateButtonState();
        return;
      }

      ReleaseActiveMuteRequests();
      _activeRequestedAudioSources = sourcesToMute;
      manager.RequestMuteSources(_activeRequestedAudioSources, fadeDuration);
      _shieldEnabled = _activeRequestedAudioSources.Length > 0;
      UpdateButtonState();
    }

    private void RefreshAllMutualZones()
    {
      if (Utilities.IsValid(manager))
      {
        manager.RefreshMutualShieldZones();
        manager.ApplyVoiceIsolation();
      }
      else
      {
        RefreshMutualShield();
      }
    }

    private bool IsSameSourceSet(AudioSource[] a, AudioSource[] b)
    {
      int aCount = CountValidSources(a);
      int bCount = CountValidSources(b);
      if (aCount != bCount) return false;
      if (aCount == 0) return true;

      for (int i = 0; i < a.Length; i++)
      {
        AudioSource source = a[i];
        if (!Utilities.IsValid(source)) continue;
        if (!SourceArrayContains(b, source)) return false;
      }

      return true;
    }

    private int CountValidSources(AudioSource[] sources)
    {
      if (sources == null) return 0;

      int count = 0;
      for (int i = 0; i < sources.Length; i++)
      {
        if (Utilities.IsValid(sources[i])) count++;
      }

      return count;
    }

    private bool SourceArrayContains(AudioSource[] sources, AudioSource source)
    {
      if (sources == null || !Utilities.IsValid(source)) return false;

      for (int i = 0; i < sources.Length; i++)
      {
        if (sources[i] == source) return true;
      }

      return false;
    }

    private bool IsManualMode()
    {
      return activationMode != ModeMutualRoom;
    }

    private bool IsMutualRoomMode()
    {
      return activationMode == ModeMutualRoom;
    }

    private AudioSource[] CollectBlockedZoneSources()
    {
      AudioSource[] collected = new AudioSource[0];
      if (blockedZones == null) return collected;

      for (int i = 0; i < blockedZones.Length; i++)
      {
        LocalAudioShieldZone zone = blockedZones[i];
        if (!Utilities.IsValid(zone)) continue;
        if (zone.gameObject == gameObject) continue;

        AudioSource[] zoneSources = zone.GetRoomAudioSources();
        collected = AddUniqueSourcesToArray(collected, zoneSources);
      }

      return collected;
    }

    private AudioSource[] AddUniqueSourcesToArray(AudioSource[] current, AudioSource[] sources)
    {
      if (sources == null) return current;

      AudioSource[] result = current;
      for (int i = 0; i < sources.Length; i++)
      {
        result = AddUniqueSourceToArray(result, sources[i]);
      }

      return result;
    }

    private AudioSource[] AddUniqueSourceToArray(AudioSource[] current, AudioSource source)
    {
      if (!Utilities.IsValid(source)) return current;
      if (current == null) current = new AudioSource[0];

      for (int i = 0; i < current.Length; i++)
      {
        if (current[i] == source) return current;
      }

      int oldLength = current.Length;
      AudioSource[] next = new AudioSource[oldLength + 1];
      for (int i = 0; i < oldLength; i++)
      {
        next[i] = current[i];
      }

      next[oldLength] = source;
      return next;
    }

    private void SetShieldEnabled(bool enabled)
    {
      if (_shieldEnabled == enabled)
      {
        UpdateButtonState();
        return;
      }

      _shieldEnabled = enabled;
      if (_shieldEnabled)
      {
        ApplyMuteRequests();
      }
      else
      {
        ReleaseActiveMuteRequests();
      }

      UpdateButtonState();
    }

    private void ApplyMuteRequests()
    {
      if (!Utilities.IsValid(manager))
      {
        Debug.LogWarning("Udon Local Audio Shield: zone has no manager.");
        return;
      }

      RefreshBlockedAudioSources();
      _activeRequestedAudioSources = CopyAudioSources(_resolvedAudioSources);
      manager.RequestMuteSources(_activeRequestedAudioSources, fadeDuration);
    }

    private void ReleaseActiveMuteRequests()
    {
      if (Utilities.IsValid(manager))
      {
        manager.ReleaseMuteSources(_activeRequestedAudioSources, fadeDuration);
      }

      _activeRequestedAudioSources = new AudioSource[0];
    }

    private void ResolveButton()
    {
      // Assigned by the editor generator. Keep this explicit because UdonSharp
      // cannot use typeof() on user-defined UdonSharpBehaviour types.
    }

    private void UpdateButtonState()
    {
      ResolveButton();
      if (Utilities.IsValid(shieldButton))
      {
        shieldButton.SetButtonState(_shieldEnabled, _localPlayerInside);
      }
    }

    private void AddUniqueResolvedSources(AudioSource[] sources)
    {
      if (sources == null) return;

      for (int i = 0; i < sources.Length; i++)
      {
        AddUniqueResolvedSource(sources[i]);
      }
    }

    private void AddUniqueResolvedSource(AudioSource source)
    {
      if (!Utilities.IsValid(source)) return;

      for (int i = 0; i < _resolvedAudioSources.Length; i++)
      {
        if (_resolvedAudioSources[i] == source) return;
      }

      int oldLength = _resolvedAudioSources.Length;
      AudioSource[] next = new AudioSource[oldLength + 1];
      for (int i = 0; i < oldLength; i++)
      {
        next[i] = _resolvedAudioSources[i];
      }

      next[oldLength] = source;
      _resolvedAudioSources = next;
    }

    private AudioSource[] CopyAudioSources(AudioSource[] sources)
    {
      if (sources == null) return new AudioSource[0];

      AudioSource[] copy = new AudioSource[sources.Length];
      for (int i = 0; i < sources.Length; i++)
      {
        copy[i] = sources[i];
      }

      return copy;
    }
  }
}

using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace ULAS
{
  [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
  public class LocalAudioShieldButton : UdonSharpBehaviour
  {
    private const int ButtonModeZone = 0;
    private const int ButtonModeMutualMaster = 1;
    private const int ButtonModeVoiceMaster = 2;

    [Header("目标")]
    [Tooltip("0 = 区域开关按钮。1 = 音源互相屏蔽总开关按钮。2 = 说话人隔离总开关按钮。")]
    [SerializeField, Range(0, 2), InspectorName("按钮模式（0区域 1音源总开关 2说话人总开关）")] public int buttonMode = 0;
    [Tooltip("总开关按钮控制的管理器。")]
    [SerializeField, InspectorName("目标管理器")] public LocalAudioShieldManager manager;
    [Tooltip("这个按钮要控制的隔音区。")]
    [SerializeField, InspectorName("目标隔音区")] public LocalAudioShieldZone zone;
    [Tooltip("Unity UI Button 组件。")]
    [SerializeField, InspectorName("按钮组件")] public Button unityButton;
    [Tooltip("普通 Unity Text 标签。")]
    [SerializeField, InspectorName("普通文字标签")] public Text labelText;
    [Tooltip("TextMeshPro 标签；如果使用 TMP 按钮，可拖到这里。")]
    [SerializeField, InspectorName("TMP 文字标签")] public TMP_Text tmpLabelText;

    [Header("按钮文字")]
    [Tooltip("隔音关闭时显示的文字。")]
    [SerializeField, InspectorName("关闭状态文字")] public string offLabel = "隔音：关闭";
    [Tooltip("隔音开启时显示的文字。")]
    [SerializeField, InspectorName("开启状态文字")] public string onLabel = "隔音：开启";

    [Header("按钮颜色")]
    [Tooltip("开启后，根据隔音开关和玩家是否在区域内自动改变按钮颜色。")]
    [SerializeField, InspectorName("启用颜色状态")] public bool useColorState = true;
    [Tooltip("要改变颜色的 UI 图形，通常是按钮上的 Image。")]
    [SerializeField, InspectorName("变色目标图形")] public Graphic targetGraphic;
    [Tooltip("隔音关闭时的按钮颜色。")]
    [SerializeField, InspectorName("关闭颜色")] public Color offColor = new Color(0.1f, 0.18f, 0.24f, 0.86f);
    [Tooltip("隔音开启时的按钮颜色。")]
    [SerializeField, InspectorName("开启颜色")] public Color onColor = new Color(0.05f, 0.42f, 0.28f, 0.9f);
    [Tooltip("玩家不在区域内、按钮不可用时的颜色。")]
    [SerializeField, InspectorName("不可用颜色")] public Color unavailableColor = new Color(0.12f, 0.12f, 0.12f, 0.5f);

    private bool _shieldEnabled;
    private bool _buttonAvailable;

    private void Start()
    {
      ResolveReferences();
      if (IsMutualMasterButton() && Utilities.IsValid(manager))
      {
        manager.RegisterMutualShieldButton(this);
        SetMasterState(manager.IsMutualShieldEnabled());
        return;
      }

      if (IsVoiceMasterButton() && Utilities.IsValid(manager))
      {
        manager.RegisterVoiceIsolationButton(this);
        SetMasterState(manager.IsVoiceIsolationEnabled());
        return;
      }

      RefreshVisualState();
    }

    public void Toggle()
    {
      ResolveReferences();
      if (IsMutualMasterButton())
      {
        if (Utilities.IsValid(manager))
        {
          manager.RegisterMutualShieldButton(this);
          manager.ToggleMutualShield();
        }
        return;
      }

      if (IsVoiceMasterButton())
      {
        if (Utilities.IsValid(manager))
        {
          manager.RegisterVoiceIsolationButton(this);
          manager.ToggleVoiceIsolation();
        }
        return;
      }

      if (Utilities.IsValid(zone))
      {
        zone.Toggle();
      }
    }

    public void SetButtonState(bool shieldEnabled, bool playerInside)
    {
      _shieldEnabled = shieldEnabled;
      _buttonAvailable = playerInside;
      ResolveReferences();
      RefreshVisualState();
    }

    public void SetMasterState(bool enabled)
    {
      _shieldEnabled = enabled;
      _buttonAvailable = true;
      ResolveReferences();
      RefreshVisualState();
    }

    public void Refresh()
    {
      ResolveReferences();
      RefreshVisualState();
    }

    private void ResolveReferences()
    {
      // The zone reference is assigned by the editor generator. Manual setups
      // should drag the zone here to avoid UdonSharp user-defined typeof() use.

      if (!Utilities.IsValid(unityButton))
      {
        unityButton = (Button)GetComponent(typeof(Button));
      }

      if (!Utilities.IsValid(labelText))
      {
        labelText = (Text)GetComponentInChildren(typeof(Text));
      }

      if (!Utilities.IsValid(tmpLabelText))
      {
        tmpLabelText = (TMP_Text)GetComponentInChildren(typeof(TMP_Text));
      }

      if (!Utilities.IsValid(targetGraphic))
      {
        if (Utilities.IsValid(unityButton))
        {
          targetGraphic = unityButton.targetGraphic;
        }
        else
        {
          targetGraphic = (Graphic)GetComponent(typeof(Graphic));
        }
      }
    }

    private void RefreshVisualState()
    {
      if (Utilities.IsValid(unityButton))
      {
        unityButton.interactable = _buttonAvailable;
      }

      string label = _shieldEnabled ? onLabel : offLabel;
      if (Utilities.IsValid(labelText)) labelText.text = label;
      if (Utilities.IsValid(tmpLabelText)) tmpLabelText.text = label;

      if (useColorState && Utilities.IsValid(targetGraphic))
      {
        if (!_buttonAvailable)
        {
          targetGraphic.color = unavailableColor;
        }
        else
        {
          targetGraphic.color = _shieldEnabled ? onColor : offColor;
        }
      }
    }

    private bool IsMutualMasterButton()
    {
      return buttonMode == ButtonModeMutualMaster;
    }

    private bool IsVoiceMasterButton()
    {
      return buttonMode == ButtonModeVoiceMaster;
    }
  }
}

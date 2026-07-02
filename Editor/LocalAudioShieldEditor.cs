using System;
using System.IO;
using System.Reflection;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRC.Udon;

namespace ULAS.Editor
{
  public static class LocalAudioShieldEditor
  {
    private const string ToolName = "Udon Local Audio Shield";
    private const string BaseAssetFolder = "Assets/PaulKoi-ULAS";
    private const string MaterialsFolder = BaseAssetFolder + "/Materials";
    private const string ZoneMaterialPath = MaterialsFolder + "/Local Audio Shield Zone.mat";
    private const string RootName = "ULAS";
    private const string ManagerName = "ULAS 管理器";
    private const string ZoneName = "ULAS 屏蔽区域";
    private const string MutualZoneAName = "房间 A 屏蔽区域";
    private const string MutualZoneBName = "房间 B 屏蔽区域";
    private const string TriggerVisualName = "区域可视范围";
    private const string ButtonCanvasName = "隔音按钮画布";
    private const string ButtonName = "隔音开关按钮";
    private const string MasterButtonCanvasName = "互相屏蔽总开关画布";
    private const string MasterButtonName = "互相屏蔽总开关按钮";
    private const string VoiceButtonCanvasName = "说话人隔离总开关画布";
    private const string VoiceButtonName = "说话人隔离总开关按钮";
    private const string LabelName = "文字";
    private const float DefaultZoneWidth = 4f;
    private const float DefaultZoneHeight = 3f;
    private const float DefaultZoneDepth = 4f;
    private const float ButtonCanvasWidth = 140f;
    private const float ButtonCanvasHeight = 42f;
    private const float ButtonCanvasScale = 0.006f;
    private const float MasterButtonSpacing = 0.96f;
    private const int ModeManualPersistent = 0;
    private const int ModeMutualRoom = 1;

    [MenuItem("Tools/Udon Local Audio Shield/生成手动开关 - 默认关闭", false, 999)]
    public static void CreateManualOffMenu()
    {
      LocalAudioShieldManager manager = FindSceneManager();
      if (manager == null)
      {
        CreateRootSetup(ModeManualPersistent, false, true);
        return;
      }

      CreateZoneUnderManager(manager, ModeManualPersistent, false, true);
    }

    [MenuItem("Tools/Udon Local Audio Shield/生成手动开关 - 默认开启", false, 1000)]
    public static void CreateManualOnMenu()
    {
      LocalAudioShieldManager manager = FindSceneManager();
      if (manager == null)
      {
        CreateRootSetup(ModeManualPersistent, true, true);
        return;
      }

      CreateZoneUnderManager(manager, ModeManualPersistent, true, true);
    }

    [MenuItem("Tools/Udon Local Audio Shield/生成互相屏蔽房间", false, 1001)]
    public static void CreateAutoRoomZoneMenu()
    {
      CreateMutualRoomPairForMenu(true, false);
    }

    [MenuItem("Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认关 + 说话人默认关", false, 1002)]
    public static void CreateAutoRoomBothOffMenu()
    {
      CreateMutualRoomPairForMenu(false, false);
    }

    [MenuItem("Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认关 + 说话人默认开", false, 1003)]
    public static void CreateAutoRoomAudioOffVoiceOnMenu()
    {
      CreateMutualRoomPairForMenu(false, true);
    }

    [MenuItem("Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认开 + 说话人默认关", false, 1004)]
    public static void CreateAutoRoomAudioOnVoiceOffMenu()
    {
      CreateMutualRoomPairForMenu(true, false);
    }

    [MenuItem("Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认开 + 说话人默认开", false, 1005)]
    public static void CreateAutoRoomBothOnMenu()
    {
      CreateMutualRoomPairForMenu(true, true);
    }

    private static void CreateMutualRoomPairForMenu(bool mutualShieldDefaultEnabled, bool voiceIsolationDefaultEnabled)
    {
      EnsureRuntimeProgramAssets();

      LocalAudioShieldManager manager = FindSceneManager();
      if (manager == null)
      {
        CreateMutualRoomPairSetup(mutualShieldDefaultEnabled, voiceIsolationDefaultEnabled);
        return;
      }

      SetManagerSwitchDefaults(manager, mutualShieldDefaultEnabled, voiceIsolationDefaultEnabled);
      CreateMutualRoomPairUnderManager(manager);
    }

    [MenuItem("Tools/Udon Local Audio Shield/Create Manager", false, 1010)]
    public static void CreateManagerMenu()
    {
      LocalAudioShieldManager manager = FindSceneManager();
      if (manager == null)
      {
        manager = CreateManagerInternal(true);
      }

      if (manager == null) return;
      Selection.activeObject = manager.gameObject;
      EditorGUIUtility.PingObject(manager.gameObject);
    }

    [MenuItem("Tools/Udon Local Audio Shield/Create Shield Zone - 手动默认关闭", false, 1011)]
    public static void CreateShieldZoneMenu()
    {
      EnsureRuntimeProgramAssets();

      LocalAudioShieldManager manager = FindTargetManager();
      if (manager == null)
      {
        CreateRootSetup(ModeManualPersistent, false, true);
        return;
      }

      CreateZoneUnderManager(manager, ModeManualPersistent, false, true);
    }

    [MenuItem("Tools/Udon Local Audio Shield/Create Shield Zone - 手动默认开启", false, 1012)]
    public static void CreateShieldZoneEnabledMenu()
    {
      EnsureRuntimeProgramAssets();

      LocalAudioShieldManager manager = FindTargetManager();
      if (manager == null)
      {
        CreateRootSetup(ModeManualPersistent, true, true);
        return;
      }

      CreateZoneUnderManager(manager, ModeManualPersistent, true, true);
    }

    [MenuItem("Tools/Udon Local Audio Shield/Create Shield Zone - 互相屏蔽房间", false, 1013)]
    public static void CreateShieldZoneAutoMenu()
    {
      EnsureRuntimeProgramAssets();

      LocalAudioShieldManager manager = FindTargetManager();
      if (manager == null)
      {
        CreateMutualRoomPairSetup();
        return;
      }

      CreateZoneUnderManager(manager, ModeMutualRoom, false, false);
    }

    [MenuItem("Tools/Udon Local Audio Shield/Create Mutual Master Switch", false, 1014)]
    public static void CreateMutualMasterSwitchMenu()
    {
      EnsureRuntimeProgramAssets();

      LocalAudioShieldManager manager = FindTargetManager();
      if (manager == null)
      {
        manager = CreateManagerInternal(true);
      }

      if (manager == null) return;

      LocalAudioShieldButton button = CreateMutualShieldMasterButton(manager);
      RefreshManagerMasterButtonList(manager);

      if (button != null)
      {
        Selection.activeObject = button.transform.parent != null ? button.transform.parent.gameObject : button.gameObject;
        EditorGUIUtility.PingObject(Selection.activeObject);
      }
    }

    [MenuItem("Tools/Udon Local Audio Shield/Create Voice Isolation Switch", false, 1015)]
    public static void CreateVoiceIsolationSwitchMenu()
    {
      EnsureRuntimeProgramAssets();

      LocalAudioShieldManager manager = FindTargetManager();
      if (manager == null)
      {
        manager = CreateManagerInternal(true);
      }

      if (manager == null) return;

      LocalAudioShieldButton button = CreateVoiceIsolationButton(manager);
      RefreshManagerVoiceButtonList(manager);

      if (button != null)
      {
        Selection.activeObject = button.transform.parent != null ? button.transform.parent.gameObject : button.gameObject;
        EditorGUIUtility.PingObject(Selection.activeObject);
      }
    }

    private static void CreateRootSetup(int activationMode, bool defaultEnabled, bool createButton)
    {
      EnsureRuntimeProgramAssets();

      GameObject rootObject = new GameObject(RootName, typeof(BoxCollider));
      Undo.RegisterCreatedObjectUndo(rootObject, "Create ULAS Setup");

      Transform selectedTransform = Selection.activeTransform;
      if (selectedTransform != null)
      {
        rootObject.transform.position = selectedTransform.position;
        rootObject.transform.rotation = selectedTransform.rotation;
      }

      LocalAudioShieldManager manager = AddOrGetUdonSharpComponent<LocalAudioShieldManager>(rootObject);
      ConfigureManager(manager);

      LocalAudioShieldZone zone = CreateZoneOnObject(rootObject, manager, activationMode, defaultEnabled, createButton);
      RefreshManagerZoneList(manager);
      if (activationMode == ModeMutualRoom)
      {
        EnsureMutualShieldMasterButton(manager);
        EnsureVoiceIsolationButton(manager);
      }

      Selection.activeObject = zone != null ? zone.gameObject : rootObject;
      EditorGUIUtility.PingObject(rootObject);
    }

    private static void CreateMutualRoomPairSetup(bool mutualShieldDefaultEnabled = true, bool voiceIsolationDefaultEnabled = false)
    {
      EnsureRuntimeProgramAssets();

      GameObject rootObject = new GameObject(RootName);
      Undo.RegisterCreatedObjectUndo(rootObject, "Create ULAS Mutual Room Pair");

      Transform selectedTransform = Selection.activeTransform;
      if (selectedTransform != null)
      {
        rootObject.transform.position = selectedTransform.position;
        rootObject.transform.rotation = selectedTransform.rotation;
      }

      LocalAudioShieldManager manager = AddOrGetUdonSharpComponent<LocalAudioShieldManager>(rootObject);
      ConfigureManager(manager, mutualShieldDefaultEnabled, voiceIsolationDefaultEnabled);
      CreateMutualRoomPairUnderManager(manager);

      Selection.activeObject = rootObject;
      EditorGUIUtility.PingObject(rootObject);
    }

    private static void CreateMutualRoomPairUnderManager(LocalAudioShieldManager manager)
    {
      if (manager == null) return;

      LocalAudioShieldZone[] existingZones = manager.GetComponentsInChildren<LocalAudioShieldZone>(true);
      float baseZ = (existingZones.Length / 2) * (DefaultZoneDepth + 1f);
      float xOffset = DefaultZoneWidth * 0.5f + 0.6f;

      LocalAudioShieldZone zoneA = CreateMutualRoomZoneChild(manager, MutualZoneAName, new Vector3(-xOffset, 0f, baseZ));
      LocalAudioShieldZone zoneB = CreateMutualRoomZoneChild(manager, MutualZoneBName, new Vector3(xOffset, 0f, baseZ));
      ConfigureMutualRoomPair(zoneA, zoneB);

      RefreshManagerZoneList(manager);
      EnsureMutualShieldMasterButton(manager);
      EnsureVoiceIsolationButton(manager);

      if (zoneA != null)
      {
        Selection.activeObject = zoneA.gameObject;
        EditorGUIUtility.PingObject(zoneA.gameObject);
      }
    }

    private static LocalAudioShieldZone CreateMutualRoomZoneChild(LocalAudioShieldManager manager, string zoneName, Vector3 localPosition)
    {
      if (manager == null) return null;

      GameObject zoneObject = new GameObject(zoneName, typeof(BoxCollider));
      Undo.RegisterCreatedObjectUndo(zoneObject, "Create Mutual Room Zone");
      zoneObject.transform.SetParent(manager.transform, false);
      zoneObject.transform.localPosition = localPosition;
      zoneObject.transform.localRotation = Quaternion.identity;

      return CreateZoneOnObject(zoneObject, manager, ModeMutualRoom, false, false);
    }

    private static void ConfigureMutualRoomPair(LocalAudioShieldZone zoneA, LocalAudioShieldZone zoneB)
    {
      if (zoneA != null && zoneB != null)
      {
        SetZoneBlockedZones(zoneA, new LocalAudioShieldZone[] { zoneB });
        SetZoneBlockedZones(zoneB, new LocalAudioShieldZone[] { zoneA });
      }
    }

    private static void SetZoneBlockedZones(LocalAudioShieldZone zone, LocalAudioShieldZone[] blockedZones)
    {
      if (zone == null) return;

      SerializedObject serializedZone = new SerializedObject(zone);
      SerializedProperty property = serializedZone.FindProperty("blockedZones");
      if (property != null)
      {
        int length = blockedZones == null ? 0 : blockedZones.Length;
        property.arraySize = length;
        for (int i = 0; i < length; i++)
        {
          property.GetArrayElementAtIndex(i).objectReferenceValue = blockedZones[i];
        }
      }

      serializedZone.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(zone);
    }

    private static LocalAudioShieldZone CreateZoneUnderManager(LocalAudioShieldManager manager, int activationMode, bool defaultEnabled, bool createButton)
    {
      if (manager == null) return null;

      GameObject zoneObject = new GameObject(ZoneName, typeof(BoxCollider));
      Undo.RegisterCreatedObjectUndo(zoneObject, "Create Shield Zone");
      zoneObject.transform.SetParent(manager.transform, false);

      Transform selectedTransform = Selection.activeTransform;
      if (selectedTransform != null && selectedTransform != manager.transform && !selectedTransform.IsChildOf(manager.transform))
      {
        zoneObject.transform.position = selectedTransform.position;
        zoneObject.transform.rotation = selectedTransform.rotation;
      }
      else
      {
        zoneObject.transform.localPosition = Vector3.zero;
        zoneObject.transform.localRotation = Quaternion.identity;
      }

      LocalAudioShieldZone zone = CreateZoneOnObject(zoneObject, manager, activationMode, defaultEnabled, createButton);
      RefreshManagerZoneList(manager);
      if (activationMode == ModeMutualRoom)
      {
        EnsureMutualShieldMasterButton(manager);
        EnsureVoiceIsolationButton(manager);
      }
      Selection.activeObject = zoneObject;
      EditorGUIUtility.PingObject(zoneObject);
      return zone;
    }

    private static LocalAudioShieldZone CreateZoneOnObject(GameObject zoneObject, LocalAudioShieldManager manager, int activationMode, bool defaultEnabled, bool createButton)
    {
      if (zoneObject == null) return null;

      BoxCollider zoneCollider = zoneObject.GetComponent<BoxCollider>();
      if (zoneCollider == null) zoneCollider = zoneObject.AddComponent<BoxCollider>();
      zoneCollider.isTrigger = true;
      zoneCollider.size = new Vector3(DefaultZoneWidth, DefaultZoneHeight, DefaultZoneDepth);

      LocalAudioShieldZone zone = AddOrGetUdonSharpComponent<LocalAudioShieldZone>(zoneObject);
      CreateZoneVisual(zoneObject);

      LocalAudioShieldButton shieldButton = createButton ? CreateShieldButton(zoneObject, zone) : null;
      if (zone != null)
      {
        SerializedObject serializedZone = new SerializedObject(zone);
        SetObject(serializedZone, "manager", manager);
        SetObject(serializedZone, "shieldButton", shieldButton);
        SetInt(serializedZone, "activationMode", activationMode);
        SetBool(serializedZone, "defaultEnabled", defaultEnabled);
        SetBool(serializedZone, "autoDisableOnExit", false);
        SetBool(serializedZone, "requirePlayerInsideToToggle", true);
        SetFloat(serializedZone, "fadeDuration", 0.25f);
        serializedZone.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(zone);
      }

      return zone;
    }

    private static LocalAudioShieldManager CreateManagerInternal(bool registerUndo)
    {
      EnsureRuntimeProgramAssets();

      GameObject managerObject = new GameObject(ManagerName);
      if (registerUndo) Undo.RegisterCreatedObjectUndo(managerObject, "Create Shield Manager");

      LocalAudioShieldManager manager = AddOrGetUdonSharpComponent<LocalAudioShieldManager>(managerObject);
      ConfigureManager(manager);

      return manager;
    }

    private static void ConfigureManager(LocalAudioShieldManager manager)
    {
      ConfigureManager(manager, true, false);
    }

    private static void ConfigureManager(LocalAudioShieldManager manager, bool mutualShieldDefaultEnabled, bool voiceIsolationDefaultEnabled)
    {
      if (manager == null) return;

      SerializedObject serializedManager = new SerializedObject(manager);
      SetFloat(serializedManager, "fadeDuration", 0.25f);
      SetBool(serializedManager, "mutualShieldEnabled", mutualShieldDefaultEnabled);
      SetBool(serializedManager, "voiceIsolationEnabled", voiceIsolationDefaultEnabled);
      SetFloat(serializedManager, "voiceMutedDistanceFar", 0f);
      SetFloat(serializedManager, "voiceDefaultDistanceNear", 0f);
      SetFloat(serializedManager, "voiceDefaultDistanceFar", 25f);
      SetFloat(serializedManager, "voiceDefaultGain", 15f);
      SetFloat(serializedManager, "voiceDefaultVolumetricRadius", 0f);
      SetBool(serializedManager, "voiceDefaultLowpass", true);
      SetFloat(serializedManager, "voiceRefreshInterval", 0.25f);
      serializedManager.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(manager);
      RefreshManagerMasterButtonList(manager);
      RefreshManagerVoiceButtonList(manager);
    }

    private static void SetManagerSwitchDefaults(LocalAudioShieldManager manager, bool mutualShieldDefaultEnabled, bool voiceIsolationDefaultEnabled)
    {
      if (manager == null) return;

      SerializedObject serializedManager = new SerializedObject(manager);
      SetBool(serializedManager, "mutualShieldEnabled", mutualShieldDefaultEnabled);
      SetBool(serializedManager, "voiceIsolationEnabled", voiceIsolationDefaultEnabled);
      serializedManager.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(manager);
    }

    private static void RefreshManagerZoneList(LocalAudioShieldManager manager)
    {
      if (manager == null) return;

      LocalAudioShieldZone[] zones = manager.GetComponentsInChildren<LocalAudioShieldZone>(true);
      SerializedObject serializedManager = new SerializedObject(manager);
      SerializedProperty property = serializedManager.FindProperty("mutualShieldZones");
      if (property != null)
      {
        property.arraySize = zones.Length;
        for (int i = 0; i < zones.Length; i++)
        {
          property.GetArrayElementAtIndex(i).objectReferenceValue = zones[i];
        }
      }

      serializedManager.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(manager);
    }

    private static LocalAudioShieldButton EnsureMutualShieldMasterButton(LocalAudioShieldManager manager)
    {
      if (manager == null) return null;

      LocalAudioShieldButton masterButton = manager.mutualShieldButton;
      if (masterButton != null && masterButton.buttonMode != 1)
      {
        masterButton = null;
      }
      if (masterButton == null)
      {
        LocalAudioShieldButton[] buttons = manager.GetComponentsInChildren<LocalAudioShieldButton>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
          if (buttons[i] != null && buttons[i].buttonMode == 1)
          {
            masterButton = buttons[i];
            break;
          }
        }
      }

      if (masterButton == null)
      {
        masterButton = CreateMutualShieldMasterButton(manager);
      }

      if (masterButton != null)
      {
        SerializedObject serializedButton = new SerializedObject(masterButton);
        SetInt(serializedButton, "buttonMode", 1);
        SetObject(serializedButton, "manager", manager);
        SetString(serializedButton, "offLabel", "互相屏蔽：关闭");
        SetString(serializedButton, "onLabel", "互相屏蔽：开启");
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(masterButton);

        SerializedObject serializedManager = new SerializedObject(manager);
        SetObject(serializedManager, "mutualShieldButton", masterButton);
        serializedManager.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
      }

      RefreshManagerMasterButtonList(manager);
      return masterButton;
    }

    private static void RefreshManagerMasterButtonList(LocalAudioShieldManager manager)
    {
      if (manager == null) return;

      bool switchEnabled = manager.mutualShieldEnabled;
      Color offColor = new Color(0.1f, 0.18f, 0.24f, 0.86f);
      Color onColor = new Color(0.05f, 0.42f, 0.28f, 0.9f);
      LocalAudioShieldButton[] buttons = manager.GetComponentsInChildren<LocalAudioShieldButton>(true);
      LocalAudioShieldButton[] masterButtons = new LocalAudioShieldButton[0];
      for (int i = 0; i < buttons.Length; i++)
      {
        LocalAudioShieldButton button = buttons[i];
        if (button == null || button.buttonMode != 1) continue;
        masterButtons = AddButtonToArray(masterButtons, button);

        SerializedObject serializedButton = new SerializedObject(button);
        SetObject(serializedButton, "manager", manager);
        SetString(serializedButton, "offLabel", "互相屏蔽：关闭");
        SetString(serializedButton, "onLabel", "互相屏蔽：开启");
        SetColor(serializedButton, "offColor", offColor);
        SetColor(serializedButton, "onColor", onColor);
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        ApplyButtonPreview(button, switchEnabled, "互相屏蔽：关闭", "互相屏蔽：开启", offColor, onColor);
        EditorUtility.SetDirty(button);
      }

      SerializedObject serializedManager = new SerializedObject(manager);
      SerializedProperty property = serializedManager.FindProperty("mutualShieldButtons");
      if (property != null)
      {
        property.arraySize = masterButtons.Length;
        for (int i = 0; i < masterButtons.Length; i++)
        {
          property.GetArrayElementAtIndex(i).objectReferenceValue = masterButtons[i];
        }
      }

      if (masterButtons.Length > 0)
      {
        SetObject(serializedManager, "mutualShieldButton", masterButtons[0]);
      }

      serializedManager.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(manager);
    }

    private static LocalAudioShieldButton EnsureVoiceIsolationButton(LocalAudioShieldManager manager)
    {
      if (manager == null) return null;

      LocalAudioShieldButton voiceButton = manager.voiceIsolationButton;
      if (voiceButton != null && voiceButton.buttonMode != 2)
      {
        voiceButton = null;
      }
      if (voiceButton == null)
      {
        LocalAudioShieldButton[] buttons = manager.GetComponentsInChildren<LocalAudioShieldButton>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
          if (buttons[i] != null && buttons[i].buttonMode == 2)
          {
            voiceButton = buttons[i];
            break;
          }
        }
      }

      if (voiceButton == null)
      {
        voiceButton = CreateVoiceIsolationButton(manager);
      }

      if (voiceButton != null)
      {
        SerializedObject serializedButton = new SerializedObject(voiceButton);
        SetInt(serializedButton, "buttonMode", 2);
        SetObject(serializedButton, "manager", manager);
        SetString(serializedButton, "offLabel", "说话人隔离：关闭");
        SetString(serializedButton, "onLabel", "说话人隔离：开启");
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(voiceButton);

        SerializedObject serializedManager = new SerializedObject(manager);
        SetObject(serializedManager, "voiceIsolationButton", voiceButton);
        serializedManager.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
      }

      RefreshManagerVoiceButtonList(manager);
      return voiceButton;
    }

    private static void RefreshManagerVoiceButtonList(LocalAudioShieldManager manager)
    {
      if (manager == null) return;

      bool switchEnabled = manager.voiceIsolationEnabled;
      Color offColor = new Color(0.1f, 0.18f, 0.24f, 0.86f);
      Color onColor = new Color(0.08f, 0.28f, 0.5f, 0.9f);
      LocalAudioShieldButton[] buttons = manager.GetComponentsInChildren<LocalAudioShieldButton>(true);
      LocalAudioShieldButton[] voiceButtons = new LocalAudioShieldButton[0];
      for (int i = 0; i < buttons.Length; i++)
      {
        LocalAudioShieldButton button = buttons[i];
        if (button == null || button.buttonMode != 2) continue;
        voiceButtons = AddButtonToArray(voiceButtons, button);

        SerializedObject serializedButton = new SerializedObject(button);
        SetObject(serializedButton, "manager", manager);
        SetString(serializedButton, "offLabel", "说话人隔离：关闭");
        SetString(serializedButton, "onLabel", "说话人隔离：开启");
        SetColor(serializedButton, "offColor", offColor);
        SetColor(serializedButton, "onColor", onColor);
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        ApplyButtonPreview(button, switchEnabled, "说话人隔离：关闭", "说话人隔离：开启", offColor, onColor);
        EditorUtility.SetDirty(button);
      }

      SerializedObject serializedManager = new SerializedObject(manager);
      SerializedProperty property = serializedManager.FindProperty("voiceIsolationButtons");
      if (property != null)
      {
        property.arraySize = voiceButtons.Length;
        for (int i = 0; i < voiceButtons.Length; i++)
        {
          property.GetArrayElementAtIndex(i).objectReferenceValue = voiceButtons[i];
        }
      }

      if (voiceButtons.Length > 0)
      {
        SetObject(serializedManager, "voiceIsolationButton", voiceButtons[0]);
      }

      serializedManager.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(manager);
    }

    private static void ApplyButtonPreview(LocalAudioShieldButton button, bool enabled, string offLabel, string onLabel, Color offColor, Color onColor)
    {
      if (button == null) return;

      Text label = button.labelText;
      if (label == null) label = button.GetComponentInChildren<Text>(true);
      if (label != null)
      {
        label.text = enabled ? onLabel : offLabel;
        EditorUtility.SetDirty(label);
      }

      Graphic graphic = button.targetGraphic;
      if (graphic == null && button.unityButton != null) graphic = button.unityButton.targetGraphic;
      if (graphic != null && button.useColorState)
      {
        graphic.color = enabled ? onColor : offColor;
        EditorUtility.SetDirty(graphic);
      }
    }

    private static LocalAudioShieldButton[] AddButtonToArray(LocalAudioShieldButton[] current, LocalAudioShieldButton button)
    {
      if (button == null) return current;
      if (current == null) current = new LocalAudioShieldButton[0];

      for (int i = 0; i < current.Length; i++)
      {
        if (current[i] == button) return current;
      }

      int oldLength = current.Length;
      LocalAudioShieldButton[] next = new LocalAudioShieldButton[oldLength + 1];
      for (int i = 0; i < oldLength; i++)
      {
        next[i] = current[i];
      }

      next[oldLength] = button;
      return next;
    }

    private static void CreateZoneVisual(GameObject zoneObject)
    {
      GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
      visual.name = TriggerVisualName;
      Undo.RegisterCreatedObjectUndo(visual, "Create Zone Visual");
      visual.transform.SetParent(zoneObject.transform, false);
      visual.transform.localPosition = Vector3.zero;
      visual.transform.localRotation = Quaternion.identity;
      visual.transform.localScale = new Vector3(DefaultZoneWidth, DefaultZoneHeight, DefaultZoneDepth);

      Collider visualCollider = visual.GetComponent<Collider>();
      if (visualCollider != null) Undo.DestroyObjectImmediate(visualCollider);

      Renderer renderer = visual.GetComponent<Renderer>();
      if (renderer != null) renderer.sharedMaterial = GetOrCreateZoneMaterial();
    }

    private static LocalAudioShieldButton CreateShieldButton(GameObject zoneObject, LocalAudioShieldZone zone)
    {
      GameObject canvasObject = new GameObject(ButtonCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BoxCollider));
      Undo.RegisterCreatedObjectUndo(canvasObject, "Create Shield Button Canvas");
      canvasObject.transform.SetParent(zoneObject.transform, false);
      canvasObject.transform.localPosition = new Vector3(0f, DefaultZoneHeight * 0.5f + 0.18f, -DefaultZoneDepth * 0.5f - 0.04f);
      canvasObject.transform.localRotation = Quaternion.identity;
      canvasObject.transform.localScale = Vector3.one * ButtonCanvasScale;

      RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
      canvasRect.sizeDelta = new Vector2(ButtonCanvasWidth, ButtonCanvasHeight);
      canvasRect.pivot = new Vector2(0.5f, 0.5f);

      Canvas canvas = canvasObject.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.WorldSpace;
      canvas.overrideSorting = true;
      canvas.sortingOrder = 50;

      CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
      scaler.dynamicPixelsPerUnit = 10f;

      GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
      raycaster.ignoreReversedGraphics = true;

      EnsureVrcUiShape(canvasObject);

      BoxCollider canvasCollider = canvasObject.GetComponent<BoxCollider>();
      canvasCollider.isTrigger = true;
      canvasCollider.center = Vector3.zero;
      canvasCollider.size = new Vector3(ButtonCanvasWidth + 24f, ButtonCanvasHeight + 24f, 8f);

      GameObject buttonObject = new GameObject(ButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
      Undo.RegisterCreatedObjectUndo(buttonObject, "Create Shield Button");
      buttonObject.transform.SetParent(canvasObject.transform, false);

      RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
      buttonRect.anchorMin = Vector2.zero;
      buttonRect.anchorMax = Vector2.one;
      buttonRect.offsetMin = new Vector2(8f, 8f);
      buttonRect.offsetMax = new Vector2(-8f, -8f);
      buttonRect.localRotation = Quaternion.identity;
      buttonRect.localScale = Vector3.one;

      Image buttonImage = buttonObject.GetComponent<Image>();
      buttonImage.color = new Color(0.1f, 0.18f, 0.24f, 0.86f);
      buttonImage.raycastTarget = true;

      Button unityButton = buttonObject.GetComponent<Button>();
      unityButton.interactable = false;
      unityButton.targetGraphic = buttonImage;
      unityButton.transition = Selectable.Transition.ColorTint;
      ColorBlock colors = unityButton.colors;
      colors.normalColor = Color.white;
      colors.highlightedColor = new Color(0.82f, 0.92f, 1f, 1f);
      colors.pressedColor = new Color(0.58f, 0.78f, 1f, 1f);
      colors.selectedColor = colors.highlightedColor;
      colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
      unityButton.colors = colors;
      Navigation navigation = unityButton.navigation;
      navigation.mode = Navigation.Mode.None;
      unityButton.navigation = navigation;

      GameObject labelObject = new GameObject(LabelName, typeof(RectTransform), typeof(Text));
      Undo.RegisterCreatedObjectUndo(labelObject, "Create Shield Button Label");
      labelObject.transform.SetParent(buttonObject.transform, false);

      RectTransform labelRect = labelObject.GetComponent<RectTransform>();
      labelRect.anchorMin = Vector2.zero;
      labelRect.anchorMax = Vector2.one;
      labelRect.offsetMin = Vector2.zero;
      labelRect.offsetMax = Vector2.zero;
      labelRect.localRotation = Quaternion.identity;
      labelRect.localScale = Vector3.one;

      Text label = labelObject.GetComponent<Text>();
      label.text = "隔音：关闭";
      label.alignment = TextAnchor.MiddleCenter;
      label.fontSize = 16;
      label.fontStyle = FontStyle.Bold;
      label.color = Color.white;
      label.raycastTarget = true;
      Font builtInFont = GetBuiltInUiFont();
      if (builtInFont != null) label.font = builtInFont;

      LocalAudioShieldButton shieldButton = AddOrGetUdonSharpComponent<LocalAudioShieldButton>(buttonObject);
      if (shieldButton != null)
      {
        SerializedObject serializedButton = new SerializedObject(shieldButton);
        SetInt(serializedButton, "buttonMode", 0);
        SetObject(serializedButton, "zone", zone);
        SetObject(serializedButton, "unityButton", unityButton);
        SetObject(serializedButton, "labelText", label);
        SetObject(serializedButton, "targetGraphic", buttonImage);
        SetString(serializedButton, "offLabel", "隔音：关闭");
        SetString(serializedButton, "onLabel", "隔音：开启");
        SetBool(serializedButton, "useColorState", true);
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(shieldButton);
      }

      WireButtonClick(unityButton, shieldButton, "Toggle");
      return shieldButton;
    }

    private static LocalAudioShieldButton CreateMutualShieldMasterButton(LocalAudioShieldManager manager)
    {
      if (manager == null) return null;

      bool switchEnabled = manager.mutualShieldEnabled;
      Color offColor = new Color(0.1f, 0.18f, 0.24f, 0.86f);
      Color onColor = new Color(0.05f, 0.42f, 0.28f, 0.9f);

      GameObject canvasObject = new GameObject(MasterButtonCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BoxCollider));
      Undo.RegisterCreatedObjectUndo(canvasObject, "Create Mutual Shield Master Button Canvas");
      canvasObject.transform.SetParent(manager.transform, false);
      canvasObject.transform.localPosition = new Vector3(0f, DefaultZoneHeight * 0.5f + 0.18f, -DefaultZoneDepth * 0.5f - 0.04f);
      canvasObject.transform.localRotation = Quaternion.identity;
      canvasObject.transform.localScale = Vector3.one * ButtonCanvasScale;

      RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
      canvasRect.sizeDelta = new Vector2(ButtonCanvasWidth, ButtonCanvasHeight);
      canvasRect.pivot = new Vector2(0.5f, 0.5f);

      Canvas canvas = canvasObject.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.WorldSpace;
      canvas.overrideSorting = true;
      canvas.sortingOrder = 60;

      CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
      scaler.dynamicPixelsPerUnit = 10f;

      GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
      raycaster.ignoreReversedGraphics = true;

      EnsureVrcUiShape(canvasObject);

      BoxCollider canvasCollider = canvasObject.GetComponent<BoxCollider>();
      canvasCollider.isTrigger = true;
      canvasCollider.center = Vector3.zero;
      canvasCollider.size = new Vector3(ButtonCanvasWidth + 24f, ButtonCanvasHeight + 24f, 8f);

      GameObject buttonObject = new GameObject(MasterButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
      Undo.RegisterCreatedObjectUndo(buttonObject, "Create Mutual Shield Master Button");
      buttonObject.transform.SetParent(canvasObject.transform, false);

      RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
      buttonRect.anchorMin = Vector2.zero;
      buttonRect.anchorMax = Vector2.one;
      buttonRect.offsetMin = new Vector2(8f, 8f);
      buttonRect.offsetMax = new Vector2(-8f, -8f);
      buttonRect.localRotation = Quaternion.identity;
      buttonRect.localScale = Vector3.one;

      Image buttonImage = buttonObject.GetComponent<Image>();
      buttonImage.color = switchEnabled ? onColor : offColor;
      buttonImage.raycastTarget = true;

      Button unityButton = buttonObject.GetComponent<Button>();
      unityButton.interactable = true;
      unityButton.targetGraphic = buttonImage;
      unityButton.transition = Selectable.Transition.ColorTint;
      ColorBlock colors = unityButton.colors;
      colors.normalColor = Color.white;
      colors.highlightedColor = new Color(0.82f, 0.92f, 1f, 1f);
      colors.pressedColor = new Color(0.58f, 0.78f, 1f, 1f);
      colors.selectedColor = colors.highlightedColor;
      colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
      unityButton.colors = colors;
      Navigation navigation = unityButton.navigation;
      navigation.mode = Navigation.Mode.None;
      unityButton.navigation = navigation;

      GameObject labelObject = new GameObject(LabelName, typeof(RectTransform), typeof(Text));
      Undo.RegisterCreatedObjectUndo(labelObject, "Create Mutual Shield Master Button Label");
      labelObject.transform.SetParent(buttonObject.transform, false);

      RectTransform labelRect = labelObject.GetComponent<RectTransform>();
      labelRect.anchorMin = Vector2.zero;
      labelRect.anchorMax = Vector2.one;
      labelRect.offsetMin = Vector2.zero;
      labelRect.offsetMax = Vector2.zero;
      labelRect.localRotation = Quaternion.identity;
      labelRect.localScale = Vector3.one;

      Text label = labelObject.GetComponent<Text>();
      label.text = switchEnabled ? "互相屏蔽：开启" : "互相屏蔽：关闭";
      label.alignment = TextAnchor.MiddleCenter;
      label.fontSize = 15;
      label.fontStyle = FontStyle.Bold;
      label.color = Color.white;
      label.raycastTarget = true;
      Font builtInFont = GetBuiltInUiFont();
      if (builtInFont != null) label.font = builtInFont;

      LocalAudioShieldButton masterButton = AddOrGetUdonSharpComponent<LocalAudioShieldButton>(buttonObject);
      if (masterButton != null)
      {
        SerializedObject serializedButton = new SerializedObject(masterButton);
        SetInt(serializedButton, "buttonMode", 1);
        SetObject(serializedButton, "manager", manager);
        SetObject(serializedButton, "unityButton", unityButton);
        SetObject(serializedButton, "labelText", label);
        SetObject(serializedButton, "targetGraphic", buttonImage);
        SetString(serializedButton, "offLabel", "互相屏蔽：关闭");
        SetString(serializedButton, "onLabel", "互相屏蔽：开启");
        SetColor(serializedButton, "offColor", offColor);
        SetColor(serializedButton, "onColor", onColor);
        SetBool(serializedButton, "useColorState", true);
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(masterButton);
      }

      WireButtonClick(unityButton, masterButton, "Toggle");
      return masterButton;
    }

    private static LocalAudioShieldButton CreateVoiceIsolationButton(LocalAudioShieldManager manager)
    {
      if (manager == null) return null;

      bool switchEnabled = manager.voiceIsolationEnabled;
      Color offColor = new Color(0.1f, 0.18f, 0.24f, 0.86f);
      Color onColor = new Color(0.08f, 0.28f, 0.5f, 0.9f);

      GameObject canvasObject = new GameObject(VoiceButtonCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BoxCollider));
      Undo.RegisterCreatedObjectUndo(canvasObject, "Create Voice Isolation Button Canvas");
      canvasObject.transform.SetParent(manager.transform, false);
      canvasObject.transform.localPosition = new Vector3(MasterButtonSpacing, DefaultZoneHeight * 0.5f + 0.18f, -DefaultZoneDepth * 0.5f - 0.04f);
      canvasObject.transform.localRotation = Quaternion.identity;
      canvasObject.transform.localScale = Vector3.one * ButtonCanvasScale;

      RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
      canvasRect.sizeDelta = new Vector2(ButtonCanvasWidth, ButtonCanvasHeight);
      canvasRect.pivot = new Vector2(0.5f, 0.5f);

      Canvas canvas = canvasObject.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.WorldSpace;
      canvas.overrideSorting = true;
      canvas.sortingOrder = 61;

      CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
      scaler.dynamicPixelsPerUnit = 10f;

      GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
      raycaster.ignoreReversedGraphics = true;

      EnsureVrcUiShape(canvasObject);

      BoxCollider canvasCollider = canvasObject.GetComponent<BoxCollider>();
      canvasCollider.isTrigger = true;
      canvasCollider.center = Vector3.zero;
      canvasCollider.size = new Vector3(ButtonCanvasWidth + 24f, ButtonCanvasHeight + 24f, 8f);

      GameObject buttonObject = new GameObject(VoiceButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
      Undo.RegisterCreatedObjectUndo(buttonObject, "Create Voice Isolation Button");
      buttonObject.transform.SetParent(canvasObject.transform, false);

      RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
      buttonRect.anchorMin = Vector2.zero;
      buttonRect.anchorMax = Vector2.one;
      buttonRect.offsetMin = new Vector2(8f, 8f);
      buttonRect.offsetMax = new Vector2(-8f, -8f);
      buttonRect.localRotation = Quaternion.identity;
      buttonRect.localScale = Vector3.one;

      Image buttonImage = buttonObject.GetComponent<Image>();
      buttonImage.color = switchEnabled ? onColor : offColor;
      buttonImage.raycastTarget = true;

      Button unityButton = buttonObject.GetComponent<Button>();
      unityButton.interactable = true;
      unityButton.targetGraphic = buttonImage;
      unityButton.transition = Selectable.Transition.ColorTint;
      ColorBlock colors = unityButton.colors;
      colors.normalColor = Color.white;
      colors.highlightedColor = new Color(0.82f, 0.92f, 1f, 1f);
      colors.pressedColor = new Color(0.58f, 0.78f, 1f, 1f);
      colors.selectedColor = colors.highlightedColor;
      colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
      unityButton.colors = colors;
      Navigation navigation = unityButton.navigation;
      navigation.mode = Navigation.Mode.None;
      unityButton.navigation = navigation;

      GameObject labelObject = new GameObject(LabelName, typeof(RectTransform), typeof(Text));
      Undo.RegisterCreatedObjectUndo(labelObject, "Create Voice Isolation Button Label");
      labelObject.transform.SetParent(buttonObject.transform, false);

      RectTransform labelRect = labelObject.GetComponent<RectTransform>();
      labelRect.anchorMin = Vector2.zero;
      labelRect.anchorMax = Vector2.one;
      labelRect.offsetMin = Vector2.zero;
      labelRect.offsetMax = Vector2.zero;
      labelRect.localRotation = Quaternion.identity;
      labelRect.localScale = Vector3.one;

      Text label = labelObject.GetComponent<Text>();
      label.text = switchEnabled ? "说话人隔离：开启" : "说话人隔离：关闭";
      label.alignment = TextAnchor.MiddleCenter;
      label.fontSize = 14;
      label.fontStyle = FontStyle.Bold;
      label.color = Color.white;
      label.raycastTarget = true;
      Font builtInFont = GetBuiltInUiFont();
      if (builtInFont != null) label.font = builtInFont;

      LocalAudioShieldButton voiceButton = AddOrGetUdonSharpComponent<LocalAudioShieldButton>(buttonObject);
      if (voiceButton != null)
      {
        SerializedObject serializedButton = new SerializedObject(voiceButton);
        SetInt(serializedButton, "buttonMode", 2);
        SetObject(serializedButton, "manager", manager);
        SetObject(serializedButton, "unityButton", unityButton);
        SetObject(serializedButton, "labelText", label);
        SetObject(serializedButton, "targetGraphic", buttonImage);
        SetString(serializedButton, "offLabel", "说话人隔离：关闭");
        SetString(serializedButton, "onLabel", "说话人隔离：开启");
        SetColor(serializedButton, "offColor", offColor);
        SetColor(serializedButton, "onColor", onColor);
        SetBool(serializedButton, "useColorState", true);
        serializedButton.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(voiceButton);
      }

      WireButtonClick(unityButton, voiceButton, "Toggle");
      return voiceButton;
    }

    private static T AddOrGetUdonSharpComponent<T>(GameObject gameObject) where T : UdonSharpBehaviour
    {
      if (gameObject == null) return null;

      T existing = gameObject.GetComponent<T>();
      if (existing != null) return existing;

      if (EnsureUdonSharpProgramAsset(typeof(T)) == null)
      {
        Debug.LogError(ToolName + ": could not create U# Program Asset for " + typeof(T).Name + ". Run UdonSharp compile, then try again.");
        return null;
      }

      Component added = TryInvokeUdonSharpAddComponent(gameObject, typeof(T));
      if (added == null) return null;

      T typed = added as T;
      if (typed == null) typed = gameObject.GetComponent<T>();
      if (typed != null) EditorUtility.SetDirty(typed);
      return typed;
    }

    private static Component TryInvokeUdonSharpAddComponent(GameObject gameObject, Type componentType)
    {
      Type extensionsType = FindType("UdonSharpEditor.UdonSharpComponentExtensions");
      if (extensionsType == null)
      {
        Debug.LogWarning(ToolName + ": UdonSharpComponentExtensions was not found.");
        return null;
      }

      MethodInfo method = extensionsType.GetMethod(
        "AddUdonSharpComponent",
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
        null,
        new Type[] { typeof(GameObject), typeof(Type) },
        null);

      if (method != null)
      {
        return TryInvokeAddComponentMethod(method, gameObject, componentType);
      }

      method = FindGenericAddUdonSharpComponentMethod(extensionsType);
      if (method != null)
      {
        return TryInvokeAddComponentMethod(method, gameObject, componentType);
      }

      Debug.LogWarning(ToolName + ": compatible AddUdonSharpComponent method was not found.");
      return null;
    }

    private static MethodInfo FindGenericAddUdonSharpComponentMethod(Type extensionsType)
    {
      MethodInfo[] methods = extensionsType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
      for (int i = 0; i < methods.Length; i++)
      {
        MethodInfo method = methods[i];
        if (method.Name != "AddUdonSharpComponent") continue;
        if (!method.IsGenericMethodDefinition) continue;

        ParameterInfo[] parameters = method.GetParameters();
        if (parameters.Length == 1 && parameters[0].ParameterType == typeof(GameObject)) return method;
      }

      return null;
    }

    private static Component TryInvokeAddComponentMethod(MethodInfo method, GameObject gameObject, Type componentType)
    {
      try
      {
        ParameterInfo[] parameters = method.GetParameters();
        object result = null;

        if (method.IsGenericMethodDefinition && parameters.Length == 1 && parameters[0].ParameterType == typeof(GameObject))
        {
          MethodInfo generic = method.MakeGenericMethod(componentType);
          result = generic.Invoke(null, new object[] { gameObject });
        }
        else if (parameters.Length == 2 && parameters[0].ParameterType == typeof(GameObject) && parameters[1].ParameterType == typeof(Type))
        {
          result = method.Invoke(null, new object[] { gameObject, componentType });
        }
        else if (parameters.Length == 2 && parameters[0].ParameterType == typeof(Type) && parameters[1].ParameterType == typeof(GameObject))
        {
          result = method.Invoke(null, new object[] { componentType, gameObject });
        }

        Component added = result as Component;
        if (added != null) return added;
      }
      catch (Exception exception)
      {
        Debug.LogWarning(ToolName + ": UdonSharp add helper failed: " + exception.Message);
      }

      return null;
    }

    private static void WireButtonClick(Button button, UdonSharpBehaviour target, string eventName)
    {
      if (button == null || target == null || string.IsNullOrEmpty(eventName)) return;

      UnityAction<string> sendEvent;
      if (!TryGetSendCustomEventAction(target, out sendEvent))
      {
        Debug.LogWarning(ToolName + ": could not wire button click to backing UdonBehaviour.");
        return;
      }

      button.onClick = new Button.ButtonClickedEvent();
      UnityEventTools.AddStringPersistentListener(button.onClick, sendEvent, eventName);
      EditorUtility.SetDirty(button);
    }

    private static bool TryGetSendCustomEventAction(UdonSharpBehaviour behaviour, out UnityAction<string> sendEvent)
    {
      sendEvent = null;
      if (behaviour == null) return false;

      try
      {
        UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(behaviour);
        if (backing != null)
        {
          sendEvent = backing.SendCustomEvent;
          return true;
        }
      }
      catch (Exception exception)
      {
        Debug.LogWarning(ToolName + ": failed to resolve backing UdonBehaviour, falling back to UdonSharp proxy. " + exception.Message);
      }

      sendEvent = behaviour.SendCustomEvent;
      return true;
    }

    private static void EnsureRuntimeProgramAssets()
    {
      EnsureUdonSharpProgramAsset(typeof(LocalAudioShieldManager));
      EnsureUdonSharpProgramAsset(typeof(LocalAudioShieldZone));
      EnsureUdonSharpProgramAsset(typeof(LocalAudioShieldButton));
    }

    private static UnityEngine.Object EnsureUdonSharpProgramAsset(Type behaviourType)
    {
      MonoScript script = FindRuntimeScript(behaviourType);
      if (script == null)
      {
        Debug.LogWarning(ToolName + ": cannot find MonoScript for " + behaviourType.Name + ".");
        return null;
      }

      string scriptPath = AssetDatabase.GetAssetPath(script);
      string directory = Path.GetDirectoryName(scriptPath);
      if (string.IsNullOrEmpty(directory)) directory = BaseAssetFolder + "/Runtime";
      directory = directory.Replace("\\", "/");
      EnsureAssetDirectory(directory);

      string expectedAssetPath = directory + "/" + behaviourType.Name + ".asset";
      UnityEngine.Object existing = FindExistingProgramAsset(script, expectedAssetPath);
      if (existing != null) return existing;

      Type programAssetType = FindType("UdonSharp.UdonSharpProgramAsset");
      if (programAssetType == null)
      {
        Debug.LogWarning(ToolName + ": cannot find UdonSharp.UdonSharpProgramAsset type.");
        return null;
      }

      string assetPath = AssetDatabase.GenerateUniqueAssetPath(expectedAssetPath);
      ScriptableObject asset = ScriptableObject.CreateInstance(programAssetType);
      if (asset == null)
      {
        Debug.LogWarning(ToolName + ": failed to create U# Program Asset for " + behaviourType.Name + ".");
        return null;
      }

      SerializedObject serialized = new SerializedObject(asset);
      SerializedProperty source = serialized.FindProperty("sourceCsScript");
      if (source == null)
      {
        Debug.LogWarning(ToolName + ": U# Program Asset has no sourceCsScript property.");
        UnityEngine.Object.DestroyImmediate(asset);
        return null;
      }

      source.objectReferenceValue = script;
      serialized.ApplyModifiedPropertiesWithoutUndo();

      AssetDatabase.CreateAsset(asset, assetPath);
      EditorUtility.SetDirty(asset);
      return asset;
    }

    private static MonoScript FindRuntimeScript(Type behaviourType)
    {
      string[] guids = AssetDatabase.FindAssets(behaviourType.Name + " t:MonoScript", new string[] { BaseAssetFolder + "/Runtime" });
      for (int i = 0; i < guids.Length; i++)
      {
        string path = AssetDatabase.GUIDToAssetPath(guids[i]);
        MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
        if (script == null) continue;
        if (script.GetClass() == behaviourType) return script;
      }

      return null;
    }

    private static UnityEngine.Object FindExistingProgramAsset(MonoScript script, string assetPath)
    {
      UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(assetPath);
      if (asset == null) return null;

      SerializedObject serialized = new SerializedObject(asset);
      SerializedProperty sourceScript = serialized.FindProperty("sourceCsScript");
      if (sourceScript != null && sourceScript.objectReferenceValue == script) return asset;

      return null;
    }

    private static Font GetBuiltInUiFont()
    {
      Font font = TryGetBuiltInFont("LegacyRuntime.ttf");
      if (font != null) return font;

      return TryGetBuiltInFont("Arial.ttf");
    }

    private static Font TryGetBuiltInFont(string fontName)
    {
      try
      {
        return Resources.GetBuiltinResource<Font>(fontName);
      }
      catch (Exception)
      {
        return null;
      }
    }

    private static Material GetOrCreateZoneMaterial()
    {
      EnsureAssetDirectory(MaterialsFolder);

      Material material = AssetDatabase.LoadAssetAtPath<Material>(ZoneMaterialPath);
      if (material != null) return material;

      Shader shader = Shader.Find("Standard");
      material = new Material(shader);
      material.name = "Local Audio Shield Zone";
      material.color = new Color(0.05f, 0.55f, 0.9f, 0.18f);
      material.SetFloat("_Mode", 3f);
      material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
      material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
      material.SetInt("_ZWrite", 0);
      material.DisableKeyword("_ALPHATEST_ON");
      material.EnableKeyword("_ALPHABLEND_ON");
      material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
      material.renderQueue = 3000;

      AssetDatabase.CreateAsset(material, ZoneMaterialPath);
      return material;
    }

    private static void EnsureVrcUiShape(GameObject canvasObject)
    {
      if (canvasObject == null) return;

      Type uiShapeType = FindVrcUiShapeType();
      if (uiShapeType == null)
      {
        Debug.LogWarning(ToolName + ": VRC_UiShape type was not found. Add VRC_UiShape to the Shield Button Canvas manually if the button is not clickable in VRChat.");
        return;
      }

      if (canvasObject.GetComponent(uiShapeType) == null)
      {
        canvasObject.AddComponent(uiShapeType);
      }
    }

    private static Type FindVrcUiShapeType()
    {
      Type uiShapeType = FindType("VRC.SDK3.Components.VRCUiShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC.SDK3.Components.VRC_UIShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC.SDK3.Components.VRC_UiShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC.SDKBase.VRCUiShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC.SDKBase.VRC_UIShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC.SDKBase.VRC_UiShape");
      if (uiShapeType == null) uiShapeType = FindType("VRCUiShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC_UIShape");
      if (uiShapeType == null) uiShapeType = FindType("VRC_UiShape");
      return uiShapeType;
    }

    private static Type FindType(string fullName)
    {
      Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
      for (int i = 0; i < assemblies.Length; i++)
      {
        Type type = assemblies[i].GetType(fullName);
        if (type != null) return type;
      }

      return null;
    }

    private static LocalAudioShieldManager FindTargetManager()
    {
      GameObject selected = Selection.activeGameObject;
      if (selected != null)
      {
        LocalAudioShieldManager selectedManager = selected.GetComponentInParent<LocalAudioShieldManager>();
        if (selectedManager != null) return selectedManager;
      }

      return FindSceneManager();
    }

    private static LocalAudioShieldManager FindSceneManager()
    {
      LocalAudioShieldManager[] managers = Resources.FindObjectsOfTypeAll<LocalAudioShieldManager>();
      for (int i = 0; i < managers.Length; i++)
      {
        LocalAudioShieldManager manager = managers[i];
        if (manager == null) continue;
        if (EditorUtility.IsPersistent(manager)) continue;

        Scene scene = manager.gameObject.scene;
        if (scene.IsValid() && scene.isLoaded) return manager;
      }

      return null;
    }

    private static void EnsureAssetDirectory(string directory)
    {
      if (string.IsNullOrEmpty(directory) || AssetDatabase.IsValidFolder(directory)) return;

      string normalized = directory.Replace("\\", "/");
      string[] parts = normalized.Split('/');
      if (parts.Length == 0 || parts[0] != "Assets") return;

      string current = "Assets";
      for (int i = 1; i < parts.Length; i++)
      {
        string next = current + "/" + parts[i];
        if (!AssetDatabase.IsValidFolder(next))
        {
          AssetDatabase.CreateFolder(current, parts[i]);
        }

        current = next;
      }
    }

    private static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
      SerializedProperty property = serialized.FindProperty(propertyName);
      if (property != null) property.objectReferenceValue = value;
    }

    private static void SetBool(SerializedObject serialized, string propertyName, bool value)
    {
      SerializedProperty property = serialized.FindProperty(propertyName);
      if (property != null) property.boolValue = value;
    }

    private static void SetInt(SerializedObject serialized, string propertyName, int value)
    {
      SerializedProperty property = serialized.FindProperty(propertyName);
      if (property != null) property.intValue = value;
    }

    private static void SetString(SerializedObject serialized, string propertyName, string value)
    {
      SerializedProperty property = serialized.FindProperty(propertyName);
      if (property != null) property.stringValue = value;
    }

    private static void SetFloat(SerializedObject serialized, string propertyName, float value)
    {
      SerializedProperty property = serialized.FindProperty(propertyName);
      if (property != null) property.floatValue = value;
    }

    private static void SetColor(SerializedObject serialized, string propertyName, Color value)
    {
      SerializedProperty property = serialized.FindProperty(propertyName);
      if (property != null) property.colorValue = value;
    }
  }

  internal static class LocalAudioShieldInspectorGui
  {
    public static void Title(string text)
    {
      EditorGUILayout.Space(6f);
      EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    public static void Property(SerializedObject serializedObject, string propertyName, string label, string tooltip)
    {
      SerializedProperty property = serializedObject.FindProperty(propertyName);
      if (property == null) return;

      EditorGUILayout.PropertyField(property, new GUIContent(label, tooltip));
    }

    public static void IntPopup(SerializedObject serializedObject, string propertyName, string label, string tooltip, string[] labels, int[] values)
    {
      SerializedProperty property = serializedObject.FindProperty(propertyName);
      if (property == null) return;

      EditorGUILayout.BeginHorizontal();
      EditorGUILayout.PrefixLabel(new GUIContent(label, tooltip));
      property.intValue = EditorGUILayout.IntPopup(property.intValue, labels, values);
      EditorGUILayout.EndHorizontal();
    }

    public static void Array(SerializedObject serializedObject, string propertyName, string label, string tooltip, string elementLabel)
    {
      SerializedProperty property = serializedObject.FindProperty(propertyName);
      if (property == null || !property.isArray) return;

      EditorGUILayout.LabelField(new GUIContent(label, tooltip), EditorStyles.boldLabel);
      EditorGUI.indentLevel++;

      int newSize = Mathf.Max(0, EditorGUILayout.IntField(new GUIContent("数量", tooltip), property.arraySize));
      if (newSize != property.arraySize) property.arraySize = newSize;

      for (int i = 0; i < property.arraySize; i++)
      {
        SerializedProperty element = property.GetArrayElementAtIndex(i);
        EditorGUILayout.PropertyField(element, new GUIContent(elementLabel + " " + (i + 1), tooltip), true);
      }

      EditorGUILayout.BeginHorizontal();
      GUILayout.FlexibleSpace();
      if (GUILayout.Button("添加一项", GUILayout.Width(86f)))
      {
        int index = property.arraySize;
        property.arraySize++;
        SerializedProperty added = property.GetArrayElementAtIndex(index);
        if (added.propertyType == SerializedPropertyType.ObjectReference)
        {
          added.objectReferenceValue = null;
        }
      }

      EditorGUI.BeginDisabledGroup(property.arraySize <= 0);
      if (GUILayout.Button("删除最后一项", GUILayout.Width(100f)))
      {
        property.arraySize--;
      }
      EditorGUI.EndDisabledGroup();
      EditorGUILayout.EndHorizontal();

      EditorGUI.indentLevel--;
      EditorGUILayout.Space(4f);
    }
  }

  [CustomEditor(typeof(LocalAudioShieldManager))]
  [CanEditMultipleObjects]
  public class LocalAudioShieldManagerInspector : UnityEditor.Editor
  {
    public override void OnInspectorGUI()
    {
      serializedObject.Update();

      EditorGUILayout.HelpBox("ULAS 隔音管理器：负责本地静音、淡入淡出、不受隔音影响列表、互相屏蔽总开关和说话人隔离总开关。", MessageType.Info);

      LocalAudioShieldInspectorGui.Title("淡入淡出");
      LocalAudioShieldInspectorGui.Property(serializedObject, "fadeDuration", "默认淡入淡出时长", "单个区域没有单独指定时使用这个值。");

      LocalAudioShieldInspectorGui.Title("不受隔音影响的音源");
      LocalAudioShieldInspectorGui.Array(serializedObject, "alwaysAudibleAudioSources", "不受任何隔音区影响的音源", "拖入这里的 AudioSource 不受任何 ULAS 隔音区影响，永远不会被本插件静音。适合 YamaPlayer 小平板、随身播放器等。", "音源");

      LocalAudioShieldInspectorGui.Title("互相屏蔽总开关");
      LocalAudioShieldInspectorGui.Property(serializedObject, "mutualShieldEnabled", "启用互相屏蔽", "关闭后，所有互相屏蔽房间区域都不会自动静音。");
      LocalAudioShieldInspectorGui.Array(serializedObject, "mutualShieldZones", "互相屏蔽区域", "参与互相屏蔽的区域。菜单生成时会自动维护。", "区域");
      LocalAudioShieldInspectorGui.Array(serializedObject, "mutualShieldButtons", "音源隔离总开关按钮列表", "所有控制互相屏蔽音源总开关的按钮。点击任意一个后，这个列表里的按钮都会同步文字和颜色。", "按钮");

      LocalAudioShieldInspectorGui.Title("说话人隔离总开关");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceIsolationEnabled", "启用说话人隔离", "关闭后，不再隔离玩家语音，并恢复 ULAS 改过的说话人语音设置。");
      LocalAudioShieldInspectorGui.Array(serializedObject, "voiceIsolationButtons", "说话人隔离总开关按钮列表", "所有控制说话人隔离总开关的按钮。点击任意一个后，这个列表里的按钮都会同步文字和颜色。", "按钮");

      LocalAudioShieldInspectorGui.Title("说话人距离设置");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceMutedDistanceFar", "隔离时远距离", "0 表示被隔离说话人对本地玩家静音。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceDefaultDistanceNear", "恢复近距离", "关闭隔离或回到同房间时恢复的近距离。VRChat 默认通常为 0。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceDefaultDistanceFar", "恢复远距离", "关闭隔离或回到同房间时恢复的远距离。VRChat 默认通常为 25。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceDefaultGain", "恢复增益", "关闭隔离或回到同房间时恢复的语音增益。VRChat 默认通常为 15。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceDefaultVolumetricRadius", "恢复空间半径", "关闭隔离或回到同房间时恢复的空间语音半径。VRChat 默认通常为 0。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceDefaultLowpass", "恢复低通", "关闭隔离或回到同房间时恢复的低通状态。VRChat 默认通常开启。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "voiceRefreshInterval", "说话人刷新间隔", "玩家移动房间时检查说话人隔离状态的间隔。");

      serializedObject.ApplyModifiedProperties();
    }
  }

  [CustomEditor(typeof(LocalAudioShieldZone))]
  [CanEditMultipleObjects]
  public class LocalAudioShieldZoneInspector : UnityEditor.Editor
  {
    private static readonly string[] ModeLabels = new string[] { "手动永续开关", "互相屏蔽房间" };
    private static readonly int[] ModeValues = new int[] { 0, 1 };

    public override void OnInspectorGUI()
    {
      serializedObject.Update();

      SerializedProperty activationMode = serializedObject.FindProperty("activationMode");
      bool mutualMode = activationMode != null && activationMode.intValue == 1;

      EditorGUILayout.HelpBox(
        mutualMode
          ? "互相屏蔽房间：本区域音源 = 这个房间自己的声音；屏蔽区域 = 玩家在本房间内时要屏蔽的其他房间。说话人隔离会用这个 BoxCollider 判断谁在同房间。"
          : "手动永续开关：玩家进入区域后按钮可用，点击后静音本区域音源。",
        MessageType.Info);

      LocalAudioShieldInspectorGui.Title("管理器");
      LocalAudioShieldInspectorGui.Property(serializedObject, "manager", "隔音管理器", "负责处理本地静音、恢复音量和多个区域叠加计数。");

      LocalAudioShieldInspectorGui.Title("声音配置");
      LocalAudioShieldInspectorGui.Array(serializedObject, "blockedAudioSources", "本区域音源", "手动模式：开启时静音这些音源。互相屏蔽模式：这些是本房间自己的音源。", "音源");

      LocalAudioShieldInspectorGui.Title("互相屏蔽");
      LocalAudioShieldInspectorGui.Array(serializedObject, "blockedZones", "屏蔽区域", "互相屏蔽模式使用。玩家在本区域内时，会屏蔽这些区域的本区域音源。", "区域");

      LocalAudioShieldInspectorGui.Title("工作模式");
      LocalAudioShieldInspectorGui.IntPopup(serializedObject, "activationMode", "工作模式", "选择这个区域的隔音逻辑。", ModeLabels, ModeValues);

      if (!mutualMode)
      {
        LocalAudioShieldInspectorGui.Property(serializedObject, "defaultEnabled", "启动时默认开启", "仅手动永续开关模式使用。");
        LocalAudioShieldInspectorGui.Property(serializedObject, "autoDisableOnExit", "离开后自动关闭隔音", "开启后，玩家离开 Trigger 时会自动关闭本隔音区。");
        LocalAudioShieldInspectorGui.Property(serializedObject, "requirePlayerInsideToToggle", "必须在区域内才能切换", "开启后，只有本地玩家在区域内时按钮才可用。");
      }

      LocalAudioShieldInspectorGui.Title("淡入淡出");
      LocalAudioShieldInspectorGui.Property(serializedObject, "fadeDuration", "淡入淡出时长", "本区域开启或关闭隔音时的音量过渡时间。0 表示立即切换。");

      LocalAudioShieldInspectorGui.Title("按钮");
      LocalAudioShieldInspectorGui.Property(serializedObject, "shieldButton", "隔音按钮", "控制这个隔音区开关的按钮脚本。菜单生成时会自动绑定。");

      serializedObject.ApplyModifiedProperties();
    }
  }

  [CustomEditor(typeof(LocalAudioShieldButton))]
  [CanEditMultipleObjects]
  public class LocalAudioShieldButtonInspector : UnityEditor.Editor
  {
    private static readonly string[] ButtonModeLabels = new string[] { "区域按钮", "音源隔离总开关", "说话人隔离总开关" };
    private static readonly int[] ButtonModeValues = new int[] { 0, 1, 2 };

    public override void OnInspectorGUI()
    {
      serializedObject.Update();

      SerializedProperty buttonMode = serializedObject.FindProperty("buttonMode");
      int mode = buttonMode != null ? buttonMode.intValue : 0;
      bool managerMode = mode == 1 || mode == 2;

      string helpText = "这个按钮控制单个手动隔音区域。";
      if (mode == 1) helpText = "这个按钮控制互相屏蔽房间的音源隔离总开关。";
      if (mode == 2) helpText = "这个按钮控制互相屏蔽房间的说话人隔离总开关。";
      EditorGUILayout.HelpBox(helpText, MessageType.Info);

      LocalAudioShieldInspectorGui.Title("目标");
      LocalAudioShieldInspectorGui.IntPopup(serializedObject, "buttonMode", "按钮模式", "区域按钮控制单个隔音区；音源总开关和说话人总开关控制同一个管理器。", ButtonModeLabels, ButtonModeValues);
      if (managerMode)
      {
        LocalAudioShieldInspectorGui.Property(serializedObject, "manager", "目标管理器", "总开关按钮控制的管理器。");
      }
      else
      {
        LocalAudioShieldInspectorGui.Property(serializedObject, "zone", "目标隔音区", "这个按钮要控制的隔音区。");
      }

      LocalAudioShieldInspectorGui.Title("UI 组件");
      LocalAudioShieldInspectorGui.Property(serializedObject, "unityButton", "按钮组件", "Unity UI Button 组件。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "labelText", "普通文字标签", "普通 Unity Text 标签。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "tmpLabelText", "TMP 文字标签", "TextMeshPro 标签。");

      LocalAudioShieldInspectorGui.Title("按钮文字");
      LocalAudioShieldInspectorGui.Property(serializedObject, "offLabel", "关闭状态文字", "关闭时显示的文字。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "onLabel", "开启状态文字", "开启时显示的文字。");

      LocalAudioShieldInspectorGui.Title("按钮颜色");
      LocalAudioShieldInspectorGui.Property(serializedObject, "useColorState", "启用颜色状态", "开启后，根据状态自动改变按钮颜色。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "targetGraphic", "变色目标图形", "要改变颜色的 UI 图形，通常是按钮上的 Image。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "offColor", "关闭颜色", "隔音关闭时的按钮颜色。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "onColor", "开启颜色", "隔音开启时的按钮颜色。");
      LocalAudioShieldInspectorGui.Property(serializedObject, "unavailableColor", "不可用颜色", "玩家不在区域内、按钮不可用时的颜色。");

      serializedObject.ApplyModifiedProperties();
    }
  }
}

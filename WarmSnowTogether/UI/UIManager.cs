using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WarmSnowTogether.Networking;
using WarmSnowTogether.Networking.Steam;
using Logger = WarmSnowTogether.Systems.Logging.Logger;

namespace WarmSnowTogether.UI
{
  public static class UIManager
  {
    private const float SceneCheckInterval = 0.4f;
    private const int MaxSceneCheckRetries = 5;
    private const float ButtonRefreshInterval = 0.5f;

    private static GameObject _uiRoot;
    private static GameObject _panelObj;
    private static Button _onlineBtn;
    private static Text _onlineBtnText;
    private static Button _leaveBtn;
    private static float _sceneCheckTimer;
    private static int _sceneCheckRetries;
    private static bool _needCheckScene;
    private static float _nextButtonRefreshTime;
    private static Font _defaultFont;

    public static void Initialise()
    {
      Logger.LogInfo("[UI] UIManager init，读取 StageControl.instance.MapID");
      _sceneCheckTimer = 0f;
      _sceneCheckRetries = 0;
      _needCheckScene = false;
      _nextButtonRefreshTime = 0f;
      _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    public static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
      _needCheckScene = true;
      _sceneCheckTimer = 0f;
      _sceneCheckRetries = 0;
    }

    public static void Update()
    {
      try
      {
        if (_needCheckScene)
        {
          _sceneCheckTimer += Time.unscaledDeltaTime;
          if (_sceneCheckTimer >= SceneCheckInterval)
          {
            _sceneCheckTimer = 0f;
            CheckSceneOnce();
          }
        }

        if (_uiRoot != null && Time.unscaledTime >= _nextButtonRefreshTime)
        {
          _nextButtonRefreshTime = Time.unscaledTime + ButtonRefreshInterval;
          RefreshButtonStates();
        }
      }
      catch (Exception e)
      {
        Logger.LogError($"[UI] Update异常：{e.Message}");
      }
    }

    private static void CheckSceneOnce()
    {
      StageControl stageCtrl = StageControl.instance;
      if (stageCtrl == null)
      {
        _sceneCheckRetries++;
        if (_sceneCheckRetries < MaxSceneCheckRetries)
        {
          return;
        }
        _needCheckScene = false;
        Logger.LogInfo("[UI] 当前场景无StageControl实例，销毁联机UI");
        DestroyUI();
        return;
      }

      _needCheckScene = false;
      int mapId = stageCtrl.MapID;
      Logger.LogInfo($"[UI] MapID = {mapId}");
      if (mapId == 5)
      {
        Logger.LogInfo("[UI] 识别佛堂(祠堂)，创建联机UI");
        CreateUI();
      }
      else
      {
        DestroyUI();
      }
    }

    private static Font ResolveFont()
    {
      try
      {
        Text existing = UnityEngine.Object.FindObjectOfType<Text>();
        if (existing != null && existing.font != null)
        {
          return existing.font;
        }
      }
      catch (Exception)
      {
      }
      if (_defaultFont == null)
      {
        _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
      }
      return _defaultFont;
    }

    private static void CreateUI()
    {
      if (_uiRoot != null) return;

      Font uiFont = ResolveFont();

      _uiRoot = new GameObject("WST_UI_Canvas");
      Canvas canvas = _uiRoot.AddComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      canvas.sortingOrder = 1000;
      CanvasScaler scaler = _uiRoot.AddComponent<CanvasScaler>();
      scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
      scaler.referenceResolution = new Vector2(1920, 1080);
      _uiRoot.AddComponent<GraphicRaycaster>();

      _panelObj = new GameObject("WST_Panel");
      _panelObj.transform.SetParent(_uiRoot.transform, false);
      Image panelImg = _panelObj.AddComponent<Image>();
      panelImg.color = new Color(0, 0, 0, 0.6f);
      panelImg.raycastTarget = false;
      RectTransform panelRt = _panelObj.GetComponent<RectTransform>();
      panelRt.anchorMin = Vector2.zero;
      panelRt.anchorMax = Vector2.zero;
      panelRt.pivot = Vector2.zero;
      panelRt.sizeDelta = new Vector2(300, 140);
      panelRt.anchoredPosition = new Vector2(24f, 24f);

      GameObject btnOnlineGo = CreateButton("联机模式", new Vector2(240, 44), new Vector2(0, 28), uiFont, out _onlineBtnText);
      btnOnlineGo.transform.SetParent(_panelObj.transform, false);
      _onlineBtn = btnOnlineGo.GetComponent<Button>();
      _onlineBtn.onClick.RemoveAllListeners();
      _onlineBtn.onClick.AddListener(() =>
      {
        Logger.LogInfo("[UI] 点击：联机模式");
        try
        {
          var lobbyMgr = SteamLobbyManager.Instance;
          if (lobbyMgr == null)
          {
            Logger.LogError("[UI] SteamLobbyManager实例为空");
            return;
          }
          if (!lobbyMgr.IsInLobby)
          {
            Logger.LogInfo("[UI] 未在大厅，自动创建主机大厅");
            lobbyMgr.CreateLobby(4);
          }
          else
          {
            Logger.LogInfo("[UI] 已存在大厅，直接打开Steam邀请弹窗");
            lobbyMgr.OpenInviteDialog();
          }
          RefreshButtonStates();
        }
        catch (Exception ex)
        {
          Logger.LogError($"[UI] 联机模式异常: {ex.Message}");
        }
      });

      GameObject btnLeaveGo = CreateButton("退出联机", new Vector2(240, 44), new Vector2(0, -28), uiFont, out _);
      btnLeaveGo.transform.SetParent(_panelObj.transform, false);
      _leaveBtn = btnLeaveGo.GetComponent<Button>();
      _leaveBtn.onClick.RemoveAllListeners();
      _leaveBtn.onClick.AddListener(() =>
      {
        Logger.LogInfo("[UI] 点击：退出联机");
        try
        {
          var lobbyMgr = SteamLobbyManager.Instance;
          if (lobbyMgr == null)
          {
            Logger.LogError("[UI] SteamLobbyManager实例为空");
            return;
          }
          lobbyMgr.LeaveLobby();
          RefreshButtonStates();
          Logger.LogInfo("[UI] 已执行退出大厅");
        }
        catch (Exception ex)
        {
          Logger.LogError($"[UI] 退出联机异常: {ex.Message}");
        }
      });

      _nextButtonRefreshTime = 0f;
      RefreshButtonStates();
    }

    private static void RefreshButtonStates()
    {
      try
      {
        SteamLobbyManager lm = SteamLobbyManager.Instance;
        NetworkManager nm = NetworkManager.Instance;
        bool inLobby = lm != null && lm.IsInLobby;
        bool isClient = nm != null && nm.IsClient;
        bool isHost = nm != null && nm.IsHost;

        if (_onlineBtnText != null)
        {
          if (inLobby)
          {
            _onlineBtnText.text = isClient ? "联机中" : "邀请好友";
          }
          else
          {
            _onlineBtnText.text = "联机模式";
          }
        }
        if (_onlineBtn != null)
        {
          _onlineBtn.interactable = !(inLobby && isClient);
        }
        if (_leaveBtn != null)
        {
          _leaveBtn.interactable = inLobby || isHost || isClient;
        }
      }
      catch (Exception)
      {
      }
    }

    private static GameObject CreateButton(string txt, Vector2 size, Vector2 pos, Font font, out Text labelText)
    {
      GameObject go = new GameObject($"Btn_{txt}");
      Image img = go.AddComponent<Image>();
      img.color = Color.gray;
      img.raycastTarget = true;
      RectTransform rt = go.GetComponent<RectTransform>();
      rt.sizeDelta = size;
      rt.anchoredPosition = pos;
      Button btn = go.AddComponent<Button>();
      ColorBlock cb = btn.colors;
      cb.normalColor = Color.gray;
      cb.highlightedColor = Color.white;
      cb.pressedColor = Color.yellow;
      cb.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.7f);
      btn.colors = cb;

      GameObject textGo = new GameObject("Text");
      textGo.transform.SetParent(go.transform, false);
      Text text = textGo.AddComponent<Text>();
      text.text = txt;
      text.fontSize = 22;
      text.color = Color.black;
      text.alignment = TextAnchor.MiddleCenter;
      text.font = font;
      RectTransform textRt = textGo.GetComponent<RectTransform>();
      textRt.anchorMin = Vector2.zero;
      textRt.anchorMax = Vector2.one;
      textRt.sizeDelta = Vector2.zero;
      labelText = text;
      return go;
    }

    public static void DestroyUI()
    {
      if (_uiRoot != null)
      {
        UnityEngine.Object.Destroy(_uiRoot);
        _uiRoot = null;
      }
      _panelObj = null;
      _onlineBtn = null;
      _onlineBtnText = null;
      _leaveBtn = null;
      Logger.LogInfo("[UI] 联机UI销毁完成");
    }
  }
}

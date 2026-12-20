using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorldDominion.Core.Simulation;
using WorldDominion.Runtime.Persistence;
using WorldDominion.Runtime.UI;

namespace WorldDominion.Runtime
{
    /// <summary>
    /// Tətbiqin giriş nöqtəsi. Səhnə boş ola bilər: bütün interfeys koddan yaradılır.
    /// </summary>
    public class AppController : MonoBehaviour
    {
        public static AppController Instance { get; private set; }

        public RectTransform Root { get; private set; }
        public ModalLayer Modals { get; private set; }
        public SaveRepository Saves { get; private set; }
        public GameSession Session { get; private set; }
        public int CurrentSlotId;

        RectTransform _screen;
        GameView _game;
        Rect _lastSafeArea;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("WorldDominion");
            DontDestroyOnLoad(go);
            go.AddComponent<AppController>();
        }

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Input.multiTouchEnabled = false;

            if (Camera.main == null)
            {
                var cam = new GameObject("Camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Theme.Background;
                cam.orthographic = true;
                cam.transform.SetParent(transform, false);
            }
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = UIKit.Panel(canvasGo.transform, Theme.Background, false, "Background");
            UIKit.Stretch(bg.rectTransform);

            Root = UIKit.Rect("SafeArea", canvasGo.transform);
            ApplySafeArea();

            _screen = UIKit.Rect("Screen", Root);
            UIKit.Stretch(_screen);

            var modalRoot = UIKit.Rect("Modals", Root);
            UIKit.Stretch(modalRoot);
            Modals = new ModalLayer(modalRoot);

            try { Saves = new SaveRepository(); }
            catch (Exception e)
            {
                Debug.LogError("SQLite açıla bilmədi: " + e);
                Saves = null;
            }

            ShowMainMenu();
        }

        void Update()
        {
            if (Screen.safeArea != _lastSafeArea) ApplySafeArea();
            if (Input.GetKeyDown(KeyCode.Escape)) OnBack();
        }

        void ApplySafeArea()
        {
            var sa = Screen.safeArea;
            _lastSafeArea = sa;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Root.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            Root.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            Root.offsetMin = Vector2.zero;
            Root.offsetMax = Vector2.zero;
        }

        void OnBack()
        {
            if (Modals.CloseTop()) return;
            if (_game != null && _game.Back()) return;
            if (_game != null)
            {
                Modals.Confirm("Ana menyuya qayıdılsın? Oyun avtomatik yadda saxlanılacaq.", "Bəli", () => { Autosave(); ShowMainMenu(); });
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Autosave();
        }

        void OnApplicationQuit() { Autosave(); }

        void OnDestroy()
        {
            if (Saves != null) Saves.Dispose();
        }

        // ------------------------------------------------------------ naviqasiya

        public RectTransform NewScreen()
        {
            Modals.CloseAll();
            UIKit.Clear(_screen);
            _game = null;
            var r = UIKit.Rect("Page", _screen);
            UIKit.Stretch(r);
            return r;
        }

        public void ShowMainMenu() { new MainMenuView(this).Build(NewScreen()); }

        public void StartSession(GameSession session, int slotId)
        {
            Session = session;
            CurrentSlotId = slotId;
            var page = NewScreen();
            _game = new GameView(this, session);
            _game.Build(page);
        }

        public void Autosave()
        {
            if (Session == null || Saves == null) return;
            try
            {
                Session.World.SyncRng();
                Saves.Save(Session.State, SaveRepository.AutosaveName, 0, true);
            }
            catch (Exception e) { Debug.LogError("Avtomatik yadda saxlama alınmadı: " + e); }
        }

        /// <summary>Əl ilə yadda saxlama. slotId = 0 yeni yer yaradır, əks halda üzərinə yazır.</summary>
        public bool SaveManual(string name, int slotId)
        {
            if (Session == null || Saves == null) return false;
            try
            {
                Session.World.SyncRng();
                CurrentSlotId = Saves.Save(Session.State, name, slotId, false);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Yadda saxlama alınmadı: " + e);
                return false;
            }
        }
    }
}

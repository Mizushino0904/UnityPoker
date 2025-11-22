using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    /// <summary>
    /// 改良版縦型スライダー対応UIBuilder
    /// Raiseボタンが確定ボタンになり、他のボタンでキャンセル
    /// </summary>
    public class UIBuilder : MonoBehaviour
    {
        [Header("Settings")]
        public bool buildOnStart = true;
        public Color backgroundColor = new Color(0.1f, 0.5f, 0.2f, 1f);
        
        [Header("Japanese Font")]
        [Tooltip("日本語対応のTMPフォントアセット（オプション）")]
        public TMP_FontAsset japaneseFontAsset;
        
        private Canvas canvas;
        private GameObject uiRoot;
        
        void Start()
        {
            if (buildOnStart)
            {
                Debug.Log("UIBuilder: UI構築を開始します...");
                StartCoroutine(BuildUIDelayed());
            }
        }
        
        System.Collections.IEnumerator BuildUIDelayed()
        {
            yield return null;
            BuildUI();
        }
        
        [ContextMenu("Build UI")]
        public void BuildUI()
        {
            Debug.Log("=== UI構築開始 ===");
            
            // TextMeshProチェック
            try
            {
                var testObj = new GameObject("TMPTest");
                var testTMP = testObj.AddComponent<TextMeshProUGUI>();
                if (testTMP == null)
                {
                    Debug.LogError("TextMeshProが正しくインストールされていません！");
                    Debug.LogError("Window > Package Manager > TextMeshPro > Import を実行してください");
                    DestroyImmediate(testObj);
                    return;
                }
                DestroyImmediate(testObj);
                Debug.Log("✓ TextMeshPro確認完了");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"TextMeshProのインポートエラー: {e.Message}");
                return;
            }
            
            CleanupExistingUI();
            Debug.Log("✓ 既存UIクリーンアップ完了");
            
            CreateCanvas();
            if (canvas == null || uiRoot == null)
            {
                Debug.LogError("Canvas/UIRootの作成に失敗しました");
                return;
            }
            Debug.Log("✓ Canvas作成完了");
            
            CreateBackground();
            Debug.Log("✓ 背景作成完了");
            
            CreateTableArea();
            Debug.Log("✓ テーブル作成完了");
            
            CreatePlayerArea();
            Debug.Log("✓ プレイヤー領域作成完了");
            
            CreateCPUArea();
            Debug.Log("✓ CPU領域作成完了");
            
            CreateCommunityCardsArea();
            Debug.Log("✓ コミュニティカード領域作成完了");
            
            CreateButtonArea();
            Debug.Log("✓ ボタン領域作成完了");
            
            CreateVerticalRaisePanel();
            Debug.Log("✓ 縦型レイズパネル作成完了");
            
            CreateGameInfoArea();
            Debug.Log("✓ ゲーム情報表示作成完了");
            
            SetupGameManager();
            Debug.Log("✓ GameManager設定完了");
            
            Debug.Log("=== UI構築完了！ ===");
        }
        
        void CleanupExistingUI()
        {
            Canvas[] existingCanvases = FindObjectsOfType<Canvas>();
            foreach (var c in existingCanvases)
            {
                if (c.gameObject.name == "PokerGameCanvas")
                {
                    DestroyImmediate(c.gameObject);
                }
            }
        }
        
        void CreateCanvas()
        {
            GameObject canvasObj = new GameObject("PokerGameCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();
            
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
            
            uiRoot = new GameObject("UIRoot");
            uiRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = uiRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.sizeDelta = Vector2.zero;
        }
        
        void CreateBackground()
        {
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(uiRoot.transform, false);
            
            Image bgImage = bg.AddComponent<Image>();
            bgImage.color = backgroundColor;
            
            RectTransform rect = bg.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
        }
        
        void CreateTableArea()
        {
            GameObject tableArea = new GameObject("TableArea");
            tableArea.transform.SetParent(uiRoot.transform, false);
            
            Image tableImage = tableArea.AddComponent<Image>();
            tableImage.color = new Color(0.05f, 0.4f, 0.15f, 1f);
            
            RectTransform rect = tableArea.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.15f, 0.25f);
            rect.anchorMax = new Vector2(0.85f, 0.75f);
            rect.sizeDelta = Vector2.zero;
            
            tableArea.AddComponent<Outline>().effectColor = new Color(0.8f, 0.6f, 0.2f, 1f);
            tableArea.GetComponent<Outline>().effectDistance = new Vector2(5, 5);
        }
        
        void CreatePlayerArea()
        {
            GameObject playerPanel = CreatePanel("PlayerPanel", uiRoot.transform,
                new Vector2(0.2f, 0.05f), new Vector2(0.8f, 0.22f),
                new Color(0.2f, 0.2f, 0.3f, 0.8f));
            
            CreateText("PlayerChipsText", playerPanel.transform,
                new Vector2(0.05f, 0.6f), new Vector2(0.45f, 0.9f),
                "Your Chips: $1000", 28, TextAlignmentOptions.Left, Color.white);
            
            GameObject playerBetText = CreateText("PlayerBetText", uiRoot.transform,
                new Vector2(0.4f, 0.25f), new Vector2(0.6f, 0.35f),
                "$0", 32, TextAlignmentOptions.Center, Color.yellow);
            
            if (playerBetText != null)
            {
                Image betBg = playerBetText.AddComponent<Image>();
                betBg.color = new Color(0, 0, 0, 0.7f);
                playerBetText.SetActive(false);
            }
            
            GameObject playerCardsContainer = new GameObject("PlayerCardsContainer");
            playerCardsContainer.transform.SetParent(playerPanel.transform, false);
            
            RectTransform cardsRect = playerCardsContainer.AddComponent<RectTransform>();
            cardsRect.anchorMin = new Vector2(0.5f, 0.1f);
            cardsRect.anchorMax = new Vector2(0.95f, 0.5f);
            cardsRect.sizeDelta = Vector2.zero;
            
            CreateText("PlayerHandText", playerPanel.transform,
                new Vector2(0.05f, 0.1f), new Vector2(0.45f, 0.5f),
                "", 20, TextAlignmentOptions.Left, Color.white);
        }
        
        void CreateCPUArea()
        {
            GameObject cpuPanel = CreatePanel("CPUPanel", uiRoot.transform,
                new Vector2(0.2f, 0.78f), new Vector2(0.8f, 0.95f),
                new Color(0.3f, 0.2f, 0.2f, 0.8f));
            
            CreateText("CPUChipsText", cpuPanel.transform,
                new Vector2(0.05f, 0.1f), new Vector2(0.45f, 0.4f),
                "CPU Chips: $1000", 28, TextAlignmentOptions.Left, Color.white);
            
            GameObject cpuBetText = CreateText("CPUBetText", uiRoot.transform,
                new Vector2(0.4f, 0.65f), new Vector2(0.6f, 0.75f),
                "$0", 32, TextAlignmentOptions.Center, Color.yellow);
            
            if (cpuBetText != null)
            {
                Image betBg = cpuBetText.AddComponent<Image>();
                betBg.color = new Color(0, 0, 0, 0.7f);
                cpuBetText.SetActive(false);
            }
            
            GameObject cpuCardsContainer = new GameObject("CPUCardsContainer");
            cpuCardsContainer.transform.SetParent(cpuPanel.transform, false);
            
            RectTransform cardsRect = cpuCardsContainer.AddComponent<RectTransform>();
            cardsRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardsRect.anchorMax = new Vector2(0.95f, 0.9f);
            cardsRect.sizeDelta = Vector2.zero;
            
            CreateText("CPUHandText", cpuPanel.transform,
                new Vector2(0.05f, 0.5f), new Vector2(0.45f, 0.9f),
                "CPU Hand: [Hidden]", 20, TextAlignmentOptions.Left, Color.white);
        }
        
        void CreateCommunityCardsArea()
        {
            GameObject communityContainer = new GameObject("CommunityCardsContainer");
            communityContainer.transform.SetParent(uiRoot.transform, false);
            
            RectTransform rect = communityContainer.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.25f, 0.42f);
            rect.anchorMax = new Vector2(0.75f, 0.58f);
            rect.sizeDelta = Vector2.zero;
        }
        
        void CreateButtonArea()
        {
            GameObject buttonPanel = CreatePanel("ButtonPanel", uiRoot.transform,
                new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.35f),
                new Color(0.1f, 0.1f, 0.1f, 0.0f));
            
            HorizontalLayoutGroup layout = buttonPanel.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            CreateButton("FoldButton", buttonPanel.transform, "Fold", new Color(0.8f, 0.2f, 0.2f));
            CreateButton("CallButton", buttonPanel.transform, "Call", new Color(0.2f, 0.6f, 0.2f));
            CreateButton("CheckButton", buttonPanel.transform, "Check", new Color(0.2f, 0.5f, 0.8f));
            CreateButton("RaiseButton", buttonPanel.transform, "Raise", new Color(0.9f, 0.7f, 0.1f));
        }
        
        void CreateVerticalRaisePanel()
        {
            // メインパネル
            GameObject raisePanel = new GameObject("VerticalRaisePanel");
            raisePanel.transform.SetParent(uiRoot.transform, false);
            
            Image panelImage = raisePanel.AddComponent<Image>();
            panelImage.color = new Color(0.12f, 0.12f, 0.12f, 0.95f);
            
            RectTransform panelRect = raisePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1, 0.5f);
            panelRect.anchorMax = new Vector2(1, 0.5f);
            panelRect.pivot = new Vector2(1, 0.5f);
            panelRect.anchoredPosition = new Vector2(-30, 0);
            panelRect.sizeDelta = new Vector2(150, 700);
            
            Outline outline = raisePanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.9f, 0.7f, 0.1f);
            outline.effectDistance = new Vector2(2, 2);
            
            // 最大額テキスト（上部）
            CreateTextInPanel("MaxAmountText", raisePanel.transform,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -25), new Vector2(130, 40),
                "$1000", 20, TextAlignmentOptions.Center, new Color(1f, 0.86f, 0.2f));
            
            // クイックアクションボタンパネル
            GameObject quickPanel = new GameObject("QuickButtonsPanel");
            quickPanel.transform.SetParent(raisePanel.transform, false);
            
            Image quickPanelImg = quickPanel.AddComponent<Image>();
            quickPanelImg.color = new Color(0, 0, 0, 0);
            
            RectTransform quickRect = quickPanel.GetComponent<RectTransform>();
            quickRect.anchorMin = new Vector2(0.5f, 1);
            quickRect.anchorMax = new Vector2(0.5f, 1);
            quickRect.pivot = new Vector2(0.5f, 1);
            quickRect.anchoredPosition = new Vector2(0, -70);
            quickRect.sizeDelta = new Vector2(130, 180);
            
            VerticalLayoutGroup quickLayout = quickPanel.AddComponent<VerticalLayoutGroup>();
            quickLayout.spacing = 5;
            quickLayout.childAlignment = TextAnchor.MiddleCenter;
            quickLayout.childForceExpandWidth = true;
            quickLayout.childForceExpandHeight = true;
            quickLayout.padding = new RectOffset(5, 5, 5, 5);
            
            // POTボタン
            CreateSmallButton("PotRaiseButton", quickPanel.transform, "POT\n$150", 
                new Color(0.7f, 0.5f, 0.2f));
            
            // 2xボタン
            CreateSmallButton("Double2xButton", quickPanel.transform, "2x\n$100", 
                new Color(0.31f, 0.55f, 0.78f));
            
            // 3xボタン
            CreateSmallButton("Triple3xButton", quickPanel.transform, "3x\n$150", 
                new Color(0.47f, 0.31f, 0.78f));
            
            // スライダー
            CreateVerticalSlider(raisePanel.transform);
            
            // 現在のレイズ額表示（中央・大きく）
            GameObject currentText = CreateTextInPanel("CurrentRaiseText", raisePanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 0), new Vector2(130, 70),
                "$250", 40, TextAlignmentOptions.Center, new Color(0.39f, 1f, 0.39f));
            
            if (currentText != null)
            {
                Image textBg = currentText.AddComponent<Image>();
                textBg.color = new Color(0.08f, 0.08f, 0.08f, 0.9f);
                textBg.transform.SetAsFirstSibling();
            }
            
            // 微調整ボタンパネル
            GameObject finePanel = new GameObject("FineAdjustPanel");
            finePanel.transform.SetParent(raisePanel.transform, false);
            
            Image finePanelImg = finePanel.AddComponent<Image>();
            finePanelImg.color = new Color(0, 0, 0, 0);
            
            RectTransform fineRect = finePanel.GetComponent<RectTransform>();
            fineRect.anchorMin = new Vector2(0.5f, 0);
            fineRect.anchorMax = new Vector2(0.5f, 0);
            fineRect.pivot = new Vector2(0.5f, 0);
            fineRect.anchoredPosition = new Vector2(0, 70);
            fineRect.sizeDelta = new Vector2(130, 120);
            
            VerticalLayoutGroup fineLayout = finePanel.AddComponent<VerticalLayoutGroup>();
            fineLayout.spacing = 5;
            fineLayout.childAlignment = TextAnchor.MiddleCenter;
            fineLayout.childForceExpandWidth = true;
            fineLayout.childForceExpandHeight = true;
            
            // -$10ボタン
            CreateSmallButton("Decrease10Button", finePanel.transform, "-\n$10", 
                new Color(0.78f, 0.31f, 0.31f));
            
            // +$10ボタン
            CreateSmallButton("Increase10Button", finePanel.transform, "+\n$10", 
                new Color(0.31f, 0.78f, 0.31f));
            
            // 最小額テキスト（下部）
            CreateTextInPanel("MinAmountText", raisePanel.transform,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0, 25), new Vector2(130, 40),
                "$20", 20, TextAlignmentOptions.Center, Color.white);
            
            // 初期は非表示
            raisePanel.SetActive(false);
        }
        
        void CreateVerticalSlider(Transform parent)
        {
            GameObject sliderObj = new GameObject("VerticalRaiseSlider");
            sliderObj.transform.SetParent(parent, false);
            
            RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.5f, 0);
            sliderRect.anchorMax = new Vector2(0.5f, 1);
            sliderRect.pivot = new Vector2(0.5f, 0.5f);
            sliderRect.anchoredPosition = Vector2.zero;
            sliderRect.offsetMin = new Vector2(-30, 200);
            sliderRect.offsetMax = new Vector2(30, -280);
            
            Slider slider = sliderObj.AddComponent<Slider>();
            slider.direction = Slider.Direction.BottomToTop; // 縦型！
            slider.minValue = 20;
            slider.maxValue = 1000;
            slider.value = 20;
            slider.wholeNumbers = true;
            
            // Background
            GameObject background = new GameObject("Background");
            background.transform.SetParent(sliderObj.transform, false);
            
            Image bgImage = background.AddComponent<Image>();
            bgImage.color = new Color(0.24f, 0.24f, 0.24f);
            
            RectTransform bgRect = background.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.5f, 0);
            bgRect.anchorMax = new Vector2(0.5f, 1);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.sizeDelta = new Vector2(10, 0);
            
            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0.5f, 0);
            fillAreaRect.anchorMax = new Vector2(0.5f, 1);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.sizeDelta = new Vector2(10, 0);
            
            // Fill
            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            
            Image fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.9f, 0.7f, 0.1f);
            
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            
            // Handle Slide Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            
            RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = new Vector2(0.5f, 0);
            handleAreaRect.anchorMax = new Vector2(0.5f, 1);
            handleAreaRect.sizeDelta = Vector2.zero;
            
            // Handle
            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = Color.white;
            
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(50, 50);
            
            // Sliderの設定
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
        }
        
        void CreateGameInfoArea()
        {
            if (uiRoot == null)
            {
                Debug.LogError("uiRoot is null!");
                return;
            }
            
            GameObject potObj = CreateText("PotText", uiRoot.transform,
                new Vector2(0.4f, 0.62f), new Vector2(0.6f, 0.7f),
                "Pot: $0", 36, TextAlignmentOptions.Center, Color.yellow);
            
            if (potObj == null)
            {
                Debug.LogError("Failed to create PotText.");
                return;
            }
            
            CreateText("GameStateText", uiRoot.transform,
                new Vector2(0.75f, 0.85f), new Vector2(0.95f, 0.95f),
                "Waiting for game", 24, TextAlignmentOptions.Right, Color.cyan);
            
            GameObject messageObj = CreateText("MessageText", uiRoot.transform,
                new Vector2(0.2f, 0.35f), new Vector2(0.8f, 0.65f),
                "", 32, TextAlignmentOptions.Center, Color.white);
            
            if (messageObj != null)
            {
                Image msgBg = messageObj.AddComponent<Image>();
                if (msgBg != null)
                {
                    msgBg.color = new Color(0, 0, 0, 0.7f);
                    messageObj.transform.SetAsLastSibling();
                }
                messageObj.SetActive(false);
            }
            
            GameObject startBtn = CreateButton("StartButton", uiRoot.transform, "Start Game", new Color(0.2f, 0.8f, 0.3f));
            if (startBtn != null)
            {
                RectTransform startRect = startBtn.GetComponent<RectTransform>();
                startRect.anchorMin = new Vector2(0.4f, 0.45f);
                startRect.anchorMax = new Vector2(0.6f, 0.55f);
                startRect.sizeDelta = Vector2.zero;
            }
        }
        
        GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            
            Image image = panel.AddComponent<Image>();
            image.color = color;
            
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = Vector2.zero;
            
            return panel;
        }
        
        GameObject CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            string text, int fontSize, TextAlignmentOptions alignment, Color color)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);
            
            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            if (tmp == null)
            {
                Debug.LogError($"Failed to add TextMeshProUGUI to {name}");
                DestroyImmediate(textObj);
                return null;
            }
            
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            
            if (japaneseFontAsset != null)
            {
                tmp.font = japaneseFontAsset;
            }
            
            RectTransform rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = Vector2.zero;
            
            return textObj;
        }
        
        GameObject CreateTextInPanel(string name, Transform parent, 
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta,
            string text, int fontSize, TextAlignmentOptions alignment, Color color)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);
            
            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            if (tmp == null)
            {
                Debug.LogError($"Failed to add TextMeshProUGUI to {name}");
                DestroyImmediate(textObj);
                return null;
            }
            
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            
            if (japaneseFontAsset != null)
            {
                tmp.font = japaneseFontAsset;
            }
            
            RectTransform rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            
            return textObj;
        }
        
        GameObject CreateButton(string name, Transform parent, string text, Color color)
        {
            GameObject buttonObj = new GameObject(name);
            buttonObj.transform.SetParent(parent, false);
            
            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = color;
            
            Button button = buttonObj.AddComponent<Button>();
            
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = color * 1.2f;
            colors.pressedColor = color * 0.8f;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            button.colors = colors;
            
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);
            
            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 28;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            
            if (japaneseFontAsset != null)
            {
                tmp.font = japaneseFontAsset;
            }
            
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            
            return buttonObj;
        }
        
        GameObject CreateSmallButton(string name, Transform parent, string text, Color color)
        {
            GameObject buttonObj = new GameObject(name);
            buttonObj.transform.SetParent(parent, false);
            
            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = color;
            
            Button button = buttonObj.AddComponent<Button>();
            
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = color * 1.2f;
            colors.pressedColor = color * 0.8f;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            button.colors = colors;
            
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);
            
            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 18;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            
            if (japaneseFontAsset != null)
            {
                tmp.font = japaneseFontAsset;
            }
            
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            
            return buttonObj;
        }
        
        void SetupGameManager()
        {
            PokerGameManager gameManager = FindObjectOfType<PokerGameManager>();
            
            if (gameManager == null)
            {
                GameObject gmObj = new GameObject("GameManager");
                gameManager = gmObj.AddComponent<PokerGameManager>();
                Debug.Log("GameManager作成完了");
            }
            
            // 基本UI参照
            gameManager.potText = GameObject.Find("PotText")?.GetComponent<TextMeshProUGUI>();
            gameManager.playerChipsText = GameObject.Find("PlayerChipsText")?.GetComponent<TextMeshProUGUI>();
            gameManager.cpuChipsText = GameObject.Find("CPUChipsText")?.GetComponent<TextMeshProUGUI>();
            gameManager.gameStateText = GameObject.Find("GameStateText")?.GetComponent<TextMeshProUGUI>();
            gameManager.messageText = GameObject.Find("MessageText")?.GetComponent<TextMeshProUGUI>();
            gameManager.playerHandText = GameObject.Find("PlayerHandText")?.GetComponent<TextMeshProUGUI>();
            gameManager.cpuHandText = GameObject.Find("CPUHandText")?.GetComponent<TextMeshProUGUI>();
            
            gameManager.playerBetText = GameObject.Find("PlayerBetText")?.GetComponent<TextMeshProUGUI>();
            gameManager.cpuBetText = GameObject.Find("CPUBetText")?.GetComponent<TextMeshProUGUI>();
            
            // メインボタン
            gameManager.foldButton = GameObject.Find("FoldButton")?.GetComponent<Button>();
            gameManager.callButton = GameObject.Find("CallButton")?.GetComponent<Button>();
            gameManager.checkButton = GameObject.Find("CheckButton")?.GetComponent<Button>();
            gameManager.raiseButton = GameObject.Find("RaiseButton")?.GetComponent<Button>();
            gameManager.startButton = GameObject.Find("StartButton")?.GetComponent<Button>();
            
            // レイズパネル
            gameManager.raisePanel = GameObject.Find("VerticalRaisePanel");
            gameManager.raiseSlider = GameObject.Find("VerticalRaiseSlider")?.GetComponent<Slider>();
            
            // 金額表示テキスト
            gameManager.minAmountText = GameObject.Find("MinAmountText")?.GetComponent<TextMeshProUGUI>();
            gameManager.maxAmountText = GameObject.Find("MaxAmountText")?.GetComponent<TextMeshProUGUI>();
            gameManager.currentRaiseText = GameObject.Find("CurrentRaiseText")?.GetComponent<TextMeshProUGUI>();
            
            // クイックアクションボタン
            gameManager.potRaiseButton = GameObject.Find("PotRaiseButton")?.GetComponent<Button>();
            gameManager.double2xButton = GameObject.Find("Double2xButton")?.GetComponent<Button>();
            gameManager.triple3xButton = GameObject.Find("Triple3xButton")?.GetComponent<Button>();
            
            // 微調整ボタン
            gameManager.increase10Button = GameObject.Find("Increase10Button")?.GetComponent<Button>();
            gameManager.decrease10Button = GameObject.Find("Decrease10Button")?.GetComponent<Button>();
            
            // カードコンテナ
            gameManager.communityCardsContainer = GameObject.Find("CommunityCardsContainer")?.transform;
            gameManager.playerCardsContainer = GameObject.Find("PlayerCardsContainer")?.transform;
            gameManager.cpuCardsContainer = GameObject.Find("CPUCardsContainer")?.transform;
            
            Debug.Log("GameManagerにUI参照を設定完了");
        }
    }
}
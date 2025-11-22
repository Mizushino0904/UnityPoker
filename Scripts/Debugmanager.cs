using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    /// <summary>
    /// デバッグ機能を管理するクラス（改善版）
    /// Dキーでデバッグモードのオン/オフを切り替え
    /// </summary>
    public class DebugManager : MonoBehaviour
    {
        [Header("Debug Settings")]
        [SerializeField] private bool debugModeInternal = false;
        public KeyCode toggleKey = KeyCode.D;
        
        [Header("UI References")]
        public GameObject debugPanel;
        public TextMeshProUGUI debugStatusText;
        
        private PokerGameManager gameManager;
        private CardVisualizer cardVisualizer;
        
        // 外部から読み取り専用でアクセスできるプロパティ
        public bool isDebugMode => debugModeInternal;
        
        void Start()
        {
            gameManager = FindObjectOfType<PokerGameManager>();
            cardVisualizer = FindObjectOfType<CardVisualizer>();
            
            // デバッグパネルがない場合は作成
            if (debugPanel == null)
            {
                CreateDebugPanel();
            }
            
            UpdateDebugDisplay();
        }
        
        void Update()
        {
            // Dキーでデバッグモードを切り替え
            if (Input.GetKeyDown(toggleKey))
            {
                ToggleDebugMode();
            }
        }
        
        public void ToggleDebugMode()
        {
            debugModeInternal = !debugModeInternal;
            UpdateDebugDisplay();
            
            // CPUの手札表示を更新
            if (gameManager != null && cardVisualizer != null)
            {
                RefreshCPUHands();
            }
            
            Debug.Log($"Debug Mode: {(debugModeInternal ? "ON" : "OFF")}");
        }
        
        void UpdateDebugDisplay()
        {
            if (debugStatusText != null)
            {
                debugStatusText.text = debugModeInternal ? "デバッグモード: ON (Dキーで切替)" : "デバッグモード: OFF (Dキーで切替)";
                debugStatusText.color = debugModeInternal ? Color.green : Color.gray;
            }
            
            if (debugPanel != null)
            {
                // デバッグパネルの背景色を変更
                Image panelImage = debugPanel.GetComponent<Image>();
                if (panelImage != null)
                {
                    panelImage.color = debugModeInternal ? new Color(0, 1, 0, 0.3f) : new Color(0.5f, 0.5f, 0.5f, 0.3f);
                }
            }
        }
        
        void RefreshCPUHands()
        {
            if (gameManager == null || cardVisualizer == null) return;
            
            // CPUプレイヤーの手札を更新
            if (gameManager.cpu != null && gameManager.cpuCardsContainer != null)
            {
                // デバッグモードでは表向き（false）、通常モードでは裏向き（true）
                cardVisualizer.DisplayPlayerCards(gameManager.cpu, gameManager.cpuCardsContainer, !debugModeInternal);
            }
        }
        
        void CreateDebugPanel()
        {
            // Canvas を探す
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("Canvas が見つかりません");
                return;
            }
            
            // デバッグパネルを作成
            debugPanel = new GameObject("DebugPanel");
            debugPanel.transform.SetParent(canvas.transform, false);
            
            RectTransform panelRect = debugPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0, 0);
            panelRect.anchorMax = new Vector2(1, 0);
            panelRect.pivot = new Vector2(0.5f, 0);
            panelRect.sizeDelta = new Vector2(0, 40);
            panelRect.anchoredPosition = new Vector2(0, 0);
            
            Image panelImage = debugPanel.AddComponent<Image>();
            panelImage.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            
            // デバッグステータステキスト
            GameObject textObj = new GameObject("DebugStatusText");
            textObj.transform.SetParent(debugPanel.transform, false);
            
            debugStatusText = textObj.AddComponent<TextMeshProUGUI>();
            debugStatusText.text = "デバッグモード: OFF (Dキーで切替)";
            debugStatusText.fontSize = 18;
            debugStatusText.color = Color.gray;
            debugStatusText.alignment = TextAlignmentOptions.Center;
            
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            
            Debug.Log("デバッグパネルを作成しました");
        }
        
        // 外部から現在のデバッグモード状態を取得（後方互換性のため残す）
        public bool IsDebugMode()
        {
            return debugModeInternal;
        }
        
        // 外部からデバッグモードを設定
        public void SetDebugMode(bool enabled)
        {
            debugModeInternal = enabled;
            UpdateDebugDisplay();
            
            if (gameManager != null && cardVisualizer != null)
            {
                RefreshCPUHands();
            }
        }
    }
}
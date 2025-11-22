using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    public enum GameState
    {
        Waiting,
        PreFlop,
        Flop,
        Turn,
        River,
        Showdown,
        GameOver
    }
    
    /// <summary>
    /// GTO戦略統合版ゲームマネージャー（改善版）
    /// </summary>
    public class PokerGameManager : MonoBehaviour
    {
        [Header("Players")]
        public Player player;
        public Player cpu;
        
        [Header("Game State")]
        public Deck deck;
        public List<Card> communityCards = new List<Card>();
        public int pot = 0;
        public int currentBet = 0;
        public int smallBlind = 10;
        public int bigBlind = 20;
        public GameState currentState = GameState.Waiting;
        
        [Header("GTO Strategy")]
        public bool useGTOStrategy = true;
        private GTOStrategy gtoStrategy;
        
        [Header("UI References")]
        public TextMeshProUGUI potText;
        public TextMeshProUGUI playerChipsText;
        public TextMeshProUGUI cpuChipsText;
        public TextMeshProUGUI gameStateText;
        public TextMeshProUGUI messageText;
        public TextMeshProUGUI playerHandText;
        public TextMeshProUGUI cpuHandText;
        
        [Header("Bet Display")]
        public TextMeshProUGUI playerBetText;
        public TextMeshProUGUI cpuBetText;
        
        [Header("Main Action Buttons")]
        public Button foldButton;
        public Button callButton;
        public Button raiseButton;
        public Button checkButton;
        public Button startButton;
        
        [Header("Raise Panel UI")]
        public GameObject raisePanel;
        public Slider raiseSlider;
        
        [Header("Amount Display Texts")]
        public TextMeshProUGUI minAmountText;
        public TextMeshProUGUI maxAmountText;
        public TextMeshProUGUI currentRaiseText;
        
        [Header("Quick Action Buttons")]
        public Button potRaiseButton;
        public Button double2xButton;
        public Button triple3xButton;
        
        [Header("Fine Adjustment Buttons")]
        public Button increase10Button;
        public Button decrease10Button;
        
        [Header("Card Display")]
        public Transform communityCardsContainer;
        public Transform playerCardsContainer;
        public Transform cpuCardsContainer;
        
        private bool waitingForPlayerAction = false;
        private bool raiseMode = false;
        private CardVisualizer cardVisualizer;
        private int currentRaiseAmount = 0;

        [Header("Debug")]
        private DebugManager debugManager;
        
        // プリフロップでの最初のアクション追跡
        private bool playerHasActedPreFlop = false;
        private bool cpuHasActedPreFlop = false;
        
        // ベッティングラウンドでのアクション追跡（フロップ以降用）
        private bool playerHasActedThisRound = false;
        private bool cpuHasActedThisRound = false;
        
        // 直前のレイズ額を追跡（ミニマムレイズ計算用）
        private int lastRaiseAmount = 0;
        
        void Start()
        {
            InitializeComponents();
            SetupButtonListeners();
            InitializePlayers();
            
            if (raisePanel) raisePanel.SetActive(false);
            
            SetButtonsEnabled(false);
            UpdateUI();
        }
        
        void InitializeComponents()
        {
            cardVisualizer = GetComponent<CardVisualizer>();
            if (cardVisualizer == null)
            {
                cardVisualizer = gameObject.AddComponent<CardVisualizer>();
            }
            
            if (deck == null)
            {
                deck = gameObject.AddComponent<Deck>();
            }
            
            gtoStrategy = GetComponent<GTOStrategy>();
            if (gtoStrategy == null && useGTOStrategy)
            {
                gtoStrategy = gameObject.AddComponent<GTOStrategy>();
                Debug.LogWarning("GTOStrategy component was not found. Added automatically. Please assign the CSV file in the Inspector!");
            }

            debugManager = FindObjectOfType<DebugManager>();
            if (debugManager == null)
            {
                GameObject debugObj = new GameObject("DebugManager");
                debugManager = debugObj.AddComponent<DebugManager>();
                Debug.Log("DebugManager作成完了");
            }
        }
        
        void SetupButtonListeners()
        {
            if (foldButton) foldButton.onClick.AddListener(OnFoldButtonClick);
            if (callButton) callButton.onClick.AddListener(OnCallButtonClick);
            if (checkButton) checkButton.onClick.AddListener(OnCheckButtonClick);
            if (raiseButton) raiseButton.onClick.AddListener(OnRaiseButtonClick);
            if (startButton) startButton.onClick.AddListener(StartNewGame);
            
            if (potRaiseButton) potRaiseButton.onClick.AddListener(SetPotRaise);
            if (double2xButton) double2xButton.onClick.AddListener(SetDouble);
            if (triple3xButton) triple3xButton.onClick.AddListener(SetTriple);
            
            if (increase10Button) increase10Button.onClick.AddListener(() => AdjustRaise(10));
            if (decrease10Button) decrease10Button.onClick.AddListener(() => AdjustRaise(-10));
            
            if (raiseSlider) raiseSlider.onValueChanged.AddListener(OnRaiseSliderChanged);
        }
        
        void InitializePlayers()
        {
            if (player == null)
            {
                GameObject playerObj = new GameObject("Player");
                player = playerObj.AddComponent<Player>();
                player.playerName = "You";
                player.chips = 1000;
            }
            
            if (cpu == null)
            {
                GameObject cpuObj = new GameObject("CPU");
                cpu = cpuObj.AddComponent<Player>();
                cpu.playerName = "CPU";
                cpu.chips = 1000;
                cpu.isAI = true;
            }
            
            player.isDealer = true;
            cpu.isDealer = false;
        }
        
        #region Button Click Handlers
        
        void OnFoldButtonClick()
        {
            if (!waitingForPlayerAction) return;
            if (raiseMode) HideRaisePanel();
            PlayerFold();
        }
        
        void OnCallButtonClick()
        {
            if (!waitingForPlayerAction) return;
            if (raiseMode) HideRaisePanel();
            PlayerCall();
        }
        
        void OnCheckButtonClick()
        {
            if (!waitingForPlayerAction) return;
            if (raiseMode) HideRaisePanel();
            PlayerCheck();
        }
        
        void OnRaiseButtonClick()
        {
            if (!waitingForPlayerAction) return;
            
            if (!raiseMode)
            {
                ShowRaisePanel();
            }
            else
            {
                ConfirmRaise();
            }
        }
        
        #endregion
        
        #region Raise Panel Methods
        
        void ShowRaisePanel()
        {
            int callAmount = currentBet - player.currentBet;
            
            // ミニマムレイズ額の正しい計算
            // ルール: 直前のレイズ額（差額）と同じ額以上を上乗せ
            int minRaiseIncrement;
            
            if (lastRaiseAmount == 0)
            {
                // 誰もレイズしていない場合、最低BBの額
                minRaiseIncrement = bigBlind;
            }
            else
            {
                // 直前のレイズ額を使用
                minRaiseIncrement = lastRaiseAmount;
            }
            
            // 最小レイズ総額 = 現在のベット + 最低レイズ増加額
            int minRaiseTotal = currentBet + minRaiseIncrement;
            int maxRaiseTotal = player.currentBet + player.chips;
            
            if (maxRaiseTotal < minRaiseTotal)
            {
                // オールインしかできない場合
                int totalBet = player.currentBet + player.chips;
                PlayerRaise(totalBet);
                return;
            }
            
            raiseMode = true;
            if (raisePanel) raisePanel.SetActive(true);
            
            currentRaiseAmount = minRaiseTotal;
            
            if (raiseSlider)
            {
                raiseSlider.minValue = minRaiseTotal;
                raiseSlider.maxValue = maxRaiseTotal;
                raiseSlider.value = minRaiseTotal;
            }
            
            UpdateRaisePanelUI(minRaiseTotal, maxRaiseTotal, minRaiseTotal);
            
            if (raiseButton)
            {
                var buttonText = raiseButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText) buttonText.text = "Confirm";
            }
        }
        
        void HideRaisePanel()
        {
            raiseMode = false;
            if (raisePanel) raisePanel.SetActive(false);
            
            if (raiseButton)
            {
                var buttonText = raiseButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText) buttonText.text = "Raise";
            }
        }
        
        void ConfirmRaise()
        {
            HideRaisePanel();
            PlayerRaise(currentRaiseAmount);
        }
        
        void SetPotRaise()
        {
            int callAmount = currentBet - player.currentBet;
            int potRaiseAmount = currentBet + pot + callAmount;
            int maxAmount = player.currentBet + player.chips;
            
            currentRaiseAmount = Mathf.Min(potRaiseAmount, maxAmount);
            if (raiseSlider) raiseSlider.value = currentRaiseAmount;
            
            UpdateRaisePanelUI((int)raiseSlider.minValue, (int)raiseSlider.maxValue, currentRaiseAmount);
        }
        
        void SetDouble()
        {
            currentRaiseAmount = currentBet * 2;
            int maxAmount = player.currentBet + player.chips;
            currentRaiseAmount = Mathf.Min(currentRaiseAmount, maxAmount);
            currentRaiseAmount = Mathf.Max(currentRaiseAmount, (int)raiseSlider.minValue);
            
            if (raiseSlider) raiseSlider.value = currentRaiseAmount;
            UpdateRaisePanelUI((int)raiseSlider.minValue, (int)raiseSlider.maxValue, currentRaiseAmount);
        }
        
        void SetTriple()
        {
            currentRaiseAmount = currentBet * 3;
            int maxAmount = player.currentBet + player.chips;
            currentRaiseAmount = Mathf.Min(currentRaiseAmount, maxAmount);
            currentRaiseAmount = Mathf.Max(currentRaiseAmount, (int)raiseSlider.minValue);
            
            if (raiseSlider) raiseSlider.value = currentRaiseAmount;
            UpdateRaisePanelUI((int)raiseSlider.minValue, (int)raiseSlider.maxValue, currentRaiseAmount);
        }
        
        void AdjustRaise(int delta)
        {
            currentRaiseAmount += delta;
            currentRaiseAmount = Mathf.Clamp(currentRaiseAmount, (int)raiseSlider.minValue, (int)raiseSlider.maxValue);
            
            if (raiseSlider) raiseSlider.value = currentRaiseAmount;
            UpdateRaisePanelUI((int)raiseSlider.minValue, (int)raiseSlider.maxValue, currentRaiseAmount);
        }
        
        void OnRaiseSliderChanged(float value)
        {
            currentRaiseAmount = Mathf.RoundToInt(value);
            UpdateRaisePanelUI((int)raiseSlider.minValue, (int)raiseSlider.maxValue, currentRaiseAmount);
        }
        
        void UpdateRaisePanelUI(int min, int max, int current)
        {
            if (minAmountText) minAmountText.text = $"Min: ${min}";
            if (maxAmountText) maxAmountText.text = $"Max: ${max}";
            if (currentRaiseText) currentRaiseText.text = $"${current}";
        }
        
        #endregion
        
        #region Player Actions
        
        void PlayerFold()
        {
            player.Fold();
            ShowMessage("You folded");
            
            playerHasActedPreFlop = true;
            playerHasActedThisRound = true;
            
            waitingForPlayerAction = false;
            SetButtonsEnabled(false);
            
            StartCoroutine(HandlePlayerFold());
        }
        
        IEnumerator HandlePlayerFold()
        {
            yield return new WaitForSeconds(1f);
            cpu.WinPot(pot);
            ShowMessage($"CPU wins ${pot}");
            UpdateUI();
            yield return EndRound();
        }
        
        void PlayerCall()
        {
            int callAmount = currentBet - player.currentBet;
            
            if (callAmount > player.chips)
            {
                callAmount = player.chips;
            }
            
            player.PlaceBet(callAmount);
            pot += callAmount;
            
            // メッセージ表示の改善
            if (callAmount == 0)
            {
                ShowMessage("You checked");
            }
            else
            {
                ShowMessage($"You called ${callAmount}");
            }
            
            playerHasActedPreFlop = true;
            playerHasActedThisRound = true;
            
            waitingForPlayerAction = false;
            SetButtonsEnabled(false);
            UpdateUI();
            
            if (CheckBettingRoundComplete())
            {
                StartCoroutine(AdvanceToNextRound());
            }
            else
            {
                StartCoroutine(CPUAction());
            }
        }
        
        void PlayerCheck()
        {
            ShowMessage("You checked");
            
            playerHasActedPreFlop = true;
            playerHasActedThisRound = true;
            
            waitingForPlayerAction = false;
            SetButtonsEnabled(false);
            UpdateUI();
            
            if (CheckBettingRoundComplete())
            {
                StartCoroutine(AdvanceToNextRound());
            }
            else
            {
                StartCoroutine(CPUAction());
            }
        }
        
        void PlayerRaise(int totalBetAmount)
        {
            int raiseAmount = totalBetAmount - player.currentBet;
            
            if (raiseAmount > player.chips)
            {
                raiseAmount = player.chips;
                totalBetAmount = player.currentBet + raiseAmount;
            }
            
            // 直前のレイズ額を記録（次のミニマムレイズ計算用）
            int previousBet = currentBet;
            lastRaiseAmount = totalBetAmount - previousBet;
            
            player.PlaceBet(raiseAmount);
            pot += raiseAmount;
            currentBet = totalBetAmount;
            
            ShowMessage($"You raised to ${totalBetAmount}");
            
            playerHasActedPreFlop = true;
            playerHasActedThisRound = true;
            
            // 相手のアクションフラグをリセット（レイズしたので相手は再度行動が必要）
            cpuHasActedPreFlop = false;
            cpuHasActedThisRound = false;
            
            waitingForPlayerAction = false;
            SetButtonsEnabled(false);
            UpdateUI();
            
            StartCoroutine(CPUAction());
        }
        
        #endregion
        
        #region CPU Actions
        
        IEnumerator CPUAction()
        {
            yield return new WaitForSeconds(1f);
            
            if (!cpu.isInHand)
            {
                yield break;
            }
            
            int callAmount = currentBet - cpu.currentBet;
            
            // GTOまたはシンプルAI
            string action = "fold";
            int raiseAmount = 0;
            
            if (useGTOStrategy && gtoStrategy != null)
            {
                var decision = gtoStrategy.GetGTODecision(
                    cpu.hand,
                    communityCards,
                    currentState,
                    cpu.isDealer,
                    currentBet,
                    cpu.currentBet,
                    pot,
                    cpu.chips
                );
                
                action = decision.action;
                raiseAmount = decision.raiseAmount;
            }
            else
            {
                action = GetSimpleAIAction(callAmount);
            }
            
            // アクション実行
            if (action == "fold")
            {
                cpu.Fold();
                ShowMessage("CPU folded");
                cpuHasActedPreFlop = true;
                cpuHasActedThisRound = true;
                UpdateUI();
                yield return new WaitForSeconds(1f);
                player.WinPot(pot);
                ShowMessage($"You win ${pot}");
                UpdateUI();
                yield return EndRound();
            }
            else if (action == "call")
            {
                if (callAmount > cpu.chips) callAmount = cpu.chips;
                cpu.PlaceBet(callAmount);
                pot += callAmount;
                
                // メッセージ表示の改善
                if (callAmount == 0)
                {
                    ShowMessage("CPU checked");
                }
                else
                {
                    ShowMessage($"CPU called ${callAmount}");
                }
                
                cpuHasActedPreFlop = true;
                cpuHasActedThisRound = true;
                UpdateUI();
                
                if (CheckBettingRoundComplete())
                {
                    yield return AdvanceToNextRound();
                }
                else
                {
                    waitingForPlayerAction = true;
                    SetButtonsEnabled(true);
                }
            }
            else if (action == "check")
            {
                ShowMessage("CPU checked");
                cpuHasActedPreFlop = true;
                cpuHasActedThisRound = true;
                UpdateUI();
                
                if (CheckBettingRoundComplete())
                {
                    yield return AdvanceToNextRound();
                }
                else
                {
                    waitingForPlayerAction = true;
                    SetButtonsEnabled(true);
                }
            }
            else if (action == "raise")
            {
                int totalBetAmount = raiseAmount;
                int actualRaiseAmount = totalBetAmount - cpu.currentBet;
                
                if (actualRaiseAmount > cpu.chips)
                {
                    actualRaiseAmount = cpu.chips;
                    totalBetAmount = cpu.currentBet + actualRaiseAmount;
                }
                
                // 直前のレイズ額を記録
                int previousBet = currentBet;
                lastRaiseAmount = totalBetAmount - previousBet;
                
                cpu.PlaceBet(actualRaiseAmount);
                pot += actualRaiseAmount;
                currentBet = totalBetAmount;
                
                ShowMessage($"CPU raised to ${totalBetAmount}");
                
                cpuHasActedPreFlop = true;
                cpuHasActedThisRound = true;
                
                // プレイヤーのアクションフラグをリセット
                playerHasActedPreFlop = false;
                playerHasActedThisRound = false;
                
                UpdateUI();
                
                waitingForPlayerAction = true;
                SetButtonsEnabled(true);
            }
        }
        
        string GetSimpleAIAction(int callAmount)
        {
            if (callAmount == 0) return "check";
            if (callAmount > cpu.chips / 2) return "fold";
            
            float random = Random.value;
            if (random < 0.7f) return "call";
            if (random < 0.9f) return "raise";
            return "fold";
        }
        
        #endregion
        
        #region Game Flow
        
        public void StartNewGame()
        {
            if (startButton) startButton.gameObject.SetActive(false);
            
            // ゲーム状態リセット
            currentState = GameState.Waiting;
            pot = 0;
            currentBet = 0;
            lastRaiseAmount = 0;
            communityCards.Clear();
            
            // コミュニティカードの視覚的なクリア
            if (cardVisualizer != null && communityCardsContainer != null)
            {
                // コミュニティカードコンテナの子オブジェクトをすべて削除
                foreach (Transform child in communityCardsContainer)
                {
                    Destroy(child.gameObject);
                }
            }
            
            // プレイヤー状態リセット
            player.ResetForNewRound();
            cpu.ResetForNewRound();
            
            // アクションフラグリセット
            playerHasActedPreFlop = false;
            cpuHasActedPreFlop = false;
            playerHasActedThisRound = false;
            cpuHasActedThisRound = false;
            
            // ディーラーボタン交代
            player.isDealer = !player.isDealer;
            cpu.isDealer = !cpu.isDealer;
            
            // デッキ初期化
            deck.InitializeDeck();
            deck.Shuffle();
            
            // ブラインドの強制ベット（改善点1）
            if (player.isDealer)
            {
                // プレイヤーがSB（ディーラー）、CPUがBB
                player.PlaceBet(smallBlind);
                cpu.PlaceBet(bigBlind);
                currentBet = bigBlind;
                pot = smallBlind + bigBlind;
                lastRaiseAmount = bigBlind; // 初期レイズ額はBB
            }
            else
            {
                // プレイヤーがBB、CPUがSB（ディーラー）
                cpu.PlaceBet(smallBlind);
                player.PlaceBet(bigBlind);
                currentBet = bigBlind;
                pot = smallBlind + bigBlind;
                lastRaiseAmount = bigBlind; // 初期レイズ額はBB
            }
            
            // カード配布
            for (int i = 0; i < 2; i++)
            {
                player.hand.Add(deck.DrawCard());
                cpu.hand.Add(deck.DrawCard());
            }
            
            // カード表示
            if (cardVisualizer != null)
            {
                cardVisualizer.DisplayPlayerCards(player, playerCardsContainer, false);
                
                // デバッグモードならCPUのカードも表示（hideCard = デバッグモードの逆）
                bool hideCardsCPU = !(debugManager != null && debugManager.isDebugMode);
                cardVisualizer.DisplayPlayerCards(cpu, cpuCardsContainer, hideCardsCPU);
            }
            
            currentState = GameState.PreFlop;
            ShowMessage("New game started! Pre-Flop");
            UpdateUI();
            
            // プリフロップのベッティング開始
            StartCoroutine(StartPreFlopBetting());
        }
        
        IEnumerator StartPreFlopBetting()
        {
            yield return new WaitForSeconds(0.5f);
            
            // プリフロップ: SB（ディーラー）が先にアクション
            if (player.isDealer)
            {
                // プレイヤーがSB（ディーラー）→ プレイヤーから
                waitingForPlayerAction = true;
                SetButtonsEnabled(true);
            }
            else
            {
                // プレイヤーがBB → CPUから
                StartCoroutine(CPUAction());
            }
        }
        
        bool CheckBettingRoundComplete()
        {
            // フォールドチェック
            if (!player.isInHand || !cpu.isInHand)
                return true;
            
            // 両者のベット額が同じか確認
            bool betsEqual = (player.currentBet == cpu.currentBet);
            
            // 両者がアクションを完了したか確認
            bool bothActed = false;
            
            if (currentState == GameState.PreFlop)
            {
                bothActed = playerHasActedPreFlop && cpuHasActedPreFlop;
            }
            else
            {
                bothActed = playerHasActedThisRound && cpuHasActedThisRound;
            }
            
            // ベット額が同じ + 両者アクション完了 = ラウンド終了
            return betsEqual && bothActed;
        }
        
        IEnumerator AdvanceToNextRound()
        {
            yield return new WaitForSeconds(1f);
            
            // 両プレイヤーのcurrentBetをリセット（次のラウンド用）
            player.currentBet = 0;
            cpu.currentBet = 0;
            currentBet = 0;
            lastRaiseAmount = 0; // 新しいラウンドなのでリセット
            
            // アクションフラグをリセット
            playerHasActedThisRound = false;
            cpuHasActedThisRound = false;
            
            if (currentState == GameState.PreFlop)
            {
                DealFlop();
                StartBettingRound();
            }
            else if (currentState == GameState.Flop)
            {
                DealTurn();
                StartBettingRound();
            }
            else if (currentState == GameState.Turn)
            {
                DealRiver();
                StartBettingRound();
            }
            else if (currentState == GameState.River)
            {
                yield return Showdown();
            }
        }
        
        void StartBettingRound()
        {
            if (currentState == GameState.PreFlop)
            {
                // プリフロップは別処理（StartPreFlopBetting）で処理済み
                return;
            }
            
            // フロップ以降: BB（非ディーラー）が先にアクション（改善点）
            if (!player.isDealer) // プレイヤーがBB
            {
                waitingForPlayerAction = true;
                SetButtonsEnabled(true);
            }
            else // プレイヤーがSB（ディーラー）
            {
                StartCoroutine(CPUAction());
            }
        }
        
        void DealFlop()
        {
            for (int i = 0; i < 3; i++)
            {
                communityCards.Add(deck.DrawCard());
            }
            currentState = GameState.Flop;
            ShowMessage("Flop");
            
            if (cardVisualizer != null)
            {
                cardVisualizer.DisplayCommunityCards(this);
            }
            
            UpdateUI();
        }
        
        void DealTurn()
        {
            communityCards.Add(deck.DrawCard());
            currentState = GameState.Turn;
            ShowMessage("Turn");
            
            if (cardVisualizer != null)
            {
                cardVisualizer.DisplayCommunityCards(this);
            }
            
            UpdateUI();
        }
        
        void DealRiver()
        {
            communityCards.Add(deck.DrawCard());
            currentState = GameState.River;
            ShowMessage("River");
            
            if (cardVisualizer != null)
            {
                cardVisualizer.DisplayCommunityCards(this);
            }
            
            UpdateUI();
        }
        
        #endregion
        
        #region Showdown & End
        
        IEnumerator Showdown()
        {
            currentState = GameState.Showdown;
            SetButtonsEnabled(false);
            
            if (cardVisualizer != null)
            {
                cardVisualizer.DisplayPlayerCards(cpu, cpuCardsContainer, false);
            }
            
            var playerResult = HandEvaluator.EvaluateHand(player.hand, communityCards);
            var cpuResult = HandEvaluator.EvaluateHand(cpu.hand, communityCards);
            
            string playerHandName = HandEvaluator.GetHandRankName(playerResult.rank);
            string cpuHandName = HandEvaluator.GetHandRankName(cpuResult.rank);
            
            ShowMessage($"Showdown!\nYou: {playerHandName}\nCPU: {cpuHandName}");
            
            yield return new WaitForSeconds(2f);
            
            int comparison = HandEvaluator.CompareHands(playerResult, cpuResult);
            
            if (comparison > 0)
            {
                player.WinPot(pot);
                string detailMessage = GetWinDetailMessage(playerResult, cpuResult, playerHandName);
                ShowMessage($"You Win! {detailMessage} - Won ${pot}");
            }
            else if (comparison < 0)
            {
                cpu.WinPot(pot);
                string detailMessage = GetWinDetailMessage(cpuResult, playerResult, cpuHandName);
                ShowMessage($"You Lose... {detailMessage} - Lost ${pot}");
            }
            else
            {
                int halfPot = pot / 2;
                player.WinPot(halfPot);
                cpu.WinPot(pot - halfPot);
                ShowMessage($"Draw! Both have {playerHandName}");
            }
            
            UpdateUI();
            yield return EndRound();
        }
        
        string GetWinDetailMessage(HandResult winner, HandResult loser, string handName)
        {
            if (winner.rank == loser.rank && winner.rankValues.Count > 0 && loser.rankValues.Count > 0)
            {
                string rankName = GetRankName(winner.rankValues[0]);
                return $"{handName} ({rankName}s)";
            }
            
            return handName;
        }
        
        string GetRankName(int rankValue)
        {
            Rank rank = (Rank)rankValue;
            switch (rank)
            {
                case Rank.Ace: return "A";
                case Rank.King: return "K";
                case Rank.Queen: return "Q";
                case Rank.Jack: return "J";
                default: return rankValue.ToString();
            }
        }
        
        IEnumerator EndRound()
        {
            SetButtonsEnabled(false);
            yield return new WaitForSeconds(3f);
            
            if (player.chips < bigBlind)
            {
                ShowMessage("Out of Chips! Game Over");
                currentState = GameState.GameOver;
                if (startButton) startButton.gameObject.SetActive(true);
                UpdateUI();
            }
            else if (cpu.chips < bigBlind)
            {
                ShowMessage("CPU Out of Chips! You Win!");
                currentState = GameState.GameOver;
                if (startButton) startButton.gameObject.SetActive(true);
                UpdateUI();
            }
            else
            {
                yield return new WaitForSeconds(2f);
                StartNewGame();
            }
        }
        
        #endregion
        
        #region UI Updates
        
        void ShowMessage(string message)
        {
            if (messageText)
            {
                messageText.text = message;
            }
            Debug.Log(message);
        }
        
        void SetButtonsEnabled(bool enabled)
        {
            if (foldButton) foldButton.interactable = enabled;
            if (callButton) callButton.interactable = enabled && (currentBet > player.currentBet);
            if (checkButton) checkButton.interactable = enabled && CanCheck();
            if (raiseButton) raiseButton.interactable = enabled && (player.chips > currentBet - player.currentBet);
        }
        
        bool CanCheck()
        {
            // 現在のベットと自分のベットが同額ならチェック可能
            if (currentBet == player.currentBet)
                return true;
            
            // プリフロップでBBの場合、全員がBB額までコールしていればチェック可能
            if (currentState == GameState.PreFlop && !player.isDealer && currentBet == bigBlind)
                return true;
                
            return false;
        }
        
        void UpdateUI()
        {
            if (potText) potText.text = $"Pot: ${pot}";
            if (playerChipsText) playerChipsText.text = $"Your Chips: ${player.chips} [{GetPlayerPosition(player)}]";
            if (cpuChipsText) cpuChipsText.text = $"CPU Chips: ${cpu.chips} [{GetPlayerPosition(cpu)}]";
            if (gameStateText) gameStateText.text = GetStateText();
            
            if (playerBetText)
            {
                if (player.currentBet > 0)
                {
                    playerBetText.text = $"${player.currentBet}";
                    playerBetText.gameObject.SetActive(true);
                }
                else
                {
                    playerBetText.gameObject.SetActive(false);
                }
            }
            
            if (cpuBetText)
            {
                if (cpu.currentBet > 0)
                {
                    cpuBetText.text = $"${cpu.currentBet}";
                    cpuBetText.gameObject.SetActive(true);
                }
                else
                {
                    cpuBetText.gameObject.SetActive(false);
                }
            }
            
            if (playerHandText && player.hand.Count > 0)
            {
                playerHandText.text = $"Your Hand: {player.hand[0].GetCardName()}, {player.hand[1].GetCardName()}";
            }
            
            if (cpuHandText && cpu.hand.Count > 0 && currentState == GameState.Showdown)
            {
                cpuHandText.text = $"CPU Hand: {cpu.hand[0].GetCardName()}, {cpu.hand[1].GetCardName()}";
            }
            else if (cpuHandText)
            {
                cpuHandText.text = "CPU Hand: [Hidden]";
            }
            
            SetButtonsEnabled(waitingForPlayerAction);
        }
        
        string GetPlayerPosition(Player p)
        {
            // 2人プレイの場合はSB/BBのみ（改善点7）
            if (p.isDealer)
                return "SB/BTN";
            else
                return "BB";
        }
        
        string GetStateText()
        {
            switch (currentState)
            {
                case GameState.Waiting: return "Waiting";
                case GameState.PreFlop: return "Pre-Flop";
                case GameState.Flop: return "Flop";
                case GameState.Turn: return "Turn";
                case GameState.River: return "River";
                case GameState.Showdown: return "Showdown";
                case GameState.GameOver: return "Game Over";
                default: return "";
            }
        }
        
        #endregion
    }
}
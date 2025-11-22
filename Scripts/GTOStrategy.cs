using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TexasHoldem
{
    /// <summary>
    /// GTOハンドレンジデータ
    /// </summary>
    [System.Serializable]
    public class GTOHandRange
    {
        public string myPosition;       // 自分のポジション（SB, BB, UTG, HJ, CO, BTN）
        public string raisePosition;    // レイズしたポジション
        public string reraisePosition;  // リレイズしたポジション
        public string callPosition;     // コールしたポジション
        public List<string> hands;      // ハンドレンジ（例: "AA", "AKs"）
        public string color;            // アクション指標（red=raise, yellow=call, green=fold, blue=特殊）
        
        public GTOHandRange(string myPos, string raisePos, string reraisePos, string callPos, string handsStr, string col)
        {
            myPosition = myPos;
            raisePosition = raisePos;
            reraisePosition = reraisePos;
            callPosition = callPos;
            color = col;
            
            // ハンドを分割してリスト化
            hands = new List<string>();
            if (!string.IsNullOrEmpty(handsStr))
            {
                string[] handArray = handsStr.Split(',');
                foreach (string hand in handArray)
                {
                    string trimmedHand = hand.Trim();
                    if (!string.IsNullOrEmpty(trimmedHand))
                    {
                        hands.Add(trimmedHand);
                    }
                }
            }
        }
        
        /// <summary>
        /// 指定したハンドがこのレンジに含まれるか
        /// </summary>
        public bool ContainsHand(string playerHand)
        {
            return hands.Contains(playerHand);
        }
    }
    
    /// <summary>
    /// GTOの決定結果
    /// </summary>
    public struct GTODecision
    {
        public string action;      // "fold", "call", "check", "raise"
        public int raiseAmount;    // レイズ時の総額
        
        public GTODecision(string act, int amount = 0)
        {
            action = act;
            raiseAmount = amount;
        }
    }
    
    /// <summary>
    /// GTOストラテジーを管理するクラス（改善版）
    /// PokerGameManagerと完全統合
    /// </summary>
    public class GTOStrategy : MonoBehaviour
    {
        [Header("GTO Data")]
        public TextAsset gtoDataCSV; // hands.csvファイル
        
        private List<GTOHandRange> gtoRanges = new List<GTOHandRange>();
        
        void Awake()
        {
            LoadGTOData();
        }
        
        /// <summary>
        /// CSVファイルからGTOデータを読み込む
        /// </summary>
        void LoadGTOData()
        {
            if (gtoDataCSV == null)
            {
                Debug.LogError("GTO CSV file is not assigned!");
                return;
            }
            
            string[] lines = gtoDataCSV.text.Split('\n');
            
            // ヘッダー行をスキップ（1行目）
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                
                // 空行やコメント行をスキップ
                if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                    continue;
                
                // CSVをパース
                string[] values = ParseCSVLine(line);
                
                if (values.Length >= 6)
                {
                    string myPos = values[0].Trim();
                    string raisePos = values[1].Trim();
                    string reraisePos = values[2].Trim();
                    string callPos = values[3].Trim();
                    string handsStr = values[4].Trim();
                    string color = values[5].Trim();
                    
                    // 有効なデータのみ追加
                    if (!string.IsNullOrEmpty(myPos) && !string.IsNullOrEmpty(handsStr))
                    {
                        GTOHandRange range = new GTOHandRange(myPos, raisePos, reraisePos, callPos, handsStr, color);
                        gtoRanges.Add(range);
                    }
                }
            }
            
            Debug.Log($"Loaded {gtoRanges.Count} GTO hand ranges");
        }
        
        /// <summary>
        /// CSVの1行をパースする（ダブルクォートに対応）
        /// </summary>
        string[] ParseCSVLine(string line)
        {
            List<string> result = new List<string>();
            bool inQuotes = false;
            string current = "";
            
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current);
                    current = "";
                }
                else
                {
                    current += c;
                }
            }
            
            result.Add(current);
            return result.ToArray();
        }
        
        /// <summary>
        /// PokerGameManagerから呼び出される統合GTOアクション決定
        /// </summary>
        public GTODecision GetGTODecision(
            List<Card> hand,
            List<Card> communityCards,
            GameState currentState,
            bool isDealer,
            int currentBet,
            int playerCurrentBet,
            int pot,
            int playerChips)
        {
            // ハンド表記を取得
            if (hand.Count < 2)
            {
                return new GTODecision("fold", 0);
            }
            
            string handNotation = GetHandNotation(hand[0], hand[1]);
            
            // ポジションを取得（2人プレイ）
            string myPosition = isDealer ? "SB" : "BB";
            
            // 現在のゲーム状況に基づいてレンジ検索パラメータを決定
            string raisePos = "";
            string reraisePos = "";
            string callPos = "";
            
            // プリフロップで誰もレイズしていない場合
            if (currentState == GameState.PreFlop && currentBet == 20) // BBのみ
            {
                // オープンレンジ
                raisePos = myPosition;
            }
            else if (currentBet > playerCurrentBet)
            {
                // 相手がベット/レイズしている
                raisePos = isDealer ? "BB" : "SB";
            }
            
            // GTOアクションを取得
            string action = GetGTOAction(myPosition, raisePos, reraisePos, callPos, handNotation);
            
            // アクションに応じたベット額を計算
            int raiseAmount = 0;
            
            if (action == "raise")
            {
                // レイズ額を計算
                raiseAmount = CalculateGTORaiseAmount(pot, currentBet, 20); // bigBlind=20固定
                
                // プレイヤーのチップ制限を考慮
                int maxBet = playerCurrentBet + playerChips;
                raiseAmount = Mathf.Min(raiseAmount, maxBet);
            }
            else if (action == "call")
            {
                // コールの場合、ベット額は不要（PokerGameManagerが計算）
                raiseAmount = 0;
            }
            
            return new GTODecision(action, raiseAmount);
        }
        
        /// <summary>
        /// 2枚のカードからハンド表記を取得（例: "AKs", "JJ", "AQo"）
        /// </summary>
        public string GetHandNotation(Card card1, Card card2)
        {
            // ランクを高い順に並べる
            Rank rank1 = card1.rank;
            Rank rank2 = card2.rank;
            
            if ((int)rank2 > (int)rank1)
            {
                Rank temp = rank1;
                rank1 = rank2;
                rank2 = temp;
            }
            
            string rankStr1 = GetRankChar(rank1);
            string rankStr2 = GetRankChar(rank2);
            
            // ペアの場合
            if (rank1 == rank2)
            {
                return rankStr1 + rankStr2;
            }
            
            // スーテッド（同じスート）
            if (card1.suit == card2.suit)
            {
                return rankStr1 + rankStr2 + "s";
            }
            
            // オフスート（異なるスート）
            return rankStr1 + rankStr2 + "o";
        }
        
        /// <summary>
        /// ランクを1文字に変換
        /// </summary>
        string GetRankChar(Rank rank)
        {
            switch (rank)
            {
                case Rank.Ace: return "A";
                case Rank.King: return "K";
                case Rank.Queen: return "Q";
                case Rank.Jack: return "J";
                case Rank.Ten: return "T";
                default: return ((int)rank).ToString();
            }
        }
        
        /// <summary>
        /// 現在の状況に基づいてGTOアクションを決定
        /// </summary>
        string GetGTOAction(
            string myPosition,
            string raisePosition,
            string reraisePosition,
            string callPosition,
            string playerHand)
        {
            // オープンレンジ判定：自分より前に誰もレイズしていない場合
            bool isOpenRange = string.IsNullOrEmpty(reraisePosition) && 
                              string.IsNullOrEmpty(callPosition) &&
                              (string.IsNullOrEmpty(raisePosition) || myPosition == raisePosition);
            
            if (isOpenRange)
            {
                // オープンレンジデータを検索
                var openRanges = gtoRanges.Where(r =>
                    r.myPosition == myPosition &&
                    r.raisePosition == myPosition &&
                    string.IsNullOrEmpty(r.reraisePosition) &&
                    string.IsNullOrEmpty(r.callPosition)
                ).ToList();
                
                if (openRanges.Count > 0)
                {
                    Debug.Log($"[GTO] Using open range for position: {myPosition}");
                    
                    // ハンドがオープンレンジに含まれるかチェック
                    foreach (var range in openRanges)
                    {
                        if (range.ContainsHand(playerHand))
                        {
                            Debug.Log($"[GTO] Hand {playerHand} found in open range ({range.color})");
                            return GetActionFromColor(range.color);
                        }
                    }
                    
                    // オープンレンジにハンドが見つからない場合はフォールド
                    Debug.Log($"[GTO] Hand {playerHand} not in open range, folding");
                    return "fold";
                }
            }
            
            // 通常のレンジ検索（参加ポジションも考慮）
            var matchingRanges = gtoRanges.Where(r =>
                r.myPosition == myPosition &&
                r.raisePosition == raisePosition &&
                r.reraisePosition == reraisePosition &&
                r.callPosition == callPosition
            ).ToList();
            
            if (matchingRanges.Count == 0)
            {
                Debug.Log($"[GTO] No matching range. myPos={myPosition}, raisePos={raisePosition}, reraisePos={reraisePosition}, callPos={callPosition}");
                
                // デフォルト行動：ベットがない場合はチェック、ある場合はフォールド
                if (string.IsNullOrEmpty(raisePosition))
                    return "check";
                else
                    return "fold";
            }
            
            // ハンドがどのレンジに含まれるかチェック
            foreach (var range in matchingRanges)
            {
                if (range.ContainsHand(playerHand))
                {
                    Debug.Log($"[GTO] Hand {playerHand} found in {range.color} range");
                    return GetActionFromColor(range.color);
                }
            }
            
            // ハンドが見つからない場合
            Debug.Log($"[GTO] Hand {playerHand} not found in any range");
            
            // デフォルト行動
            if (string.IsNullOrEmpty(raisePosition))
                return "check";
            else
                return "fold";
        }
        
        /// <summary>
        /// カラーコードからアクションを取得
        /// </summary>
        string GetActionFromColor(string color)
        {
            switch (color.ToLower())
            {
                case "red":
                    // 赤 = レイズ
                    return "raise";
                    
                case "yellow":
                    // 黄 = レイズかコール（確率的に選択）
                    return Random.value > 0.5f ? "raise" : "call";
                    
                case "blue":
                    // 青 = レイズかフォールド（確率的に選択）
                    return Random.value > 0.5f ? "raise" : "fold";
                    
                case "green":
                    // 緑 = コール
                    return "call";
                    
                default:
                    // それ以外 = フォールド
                    return "fold";
            }
        }
        
        /// <summary>
        /// ポジション名を取得（テキサスホールデム ヘッズアップ用）
        /// </summary>
        public string GetPositionName(Player player, Player opponent)
        {
            // ヘッズアップでは：
            // Dealerボタン = SB (Small Blind)
            // もう一方 = BB (Big Blind)
            
            if (player.isDealer)
            {
                return "SB";
            }
            else
            {
                return "BB";
            }
        }
        
        /// <summary>
        /// レイズ額を計算（GTOベース）
        /// </summary>
        public int CalculateGTORaiseAmount(int pot, int currentBet, int bigBlind)
        {
            // GTOでは一般的に2.5BB～3BBのレイズ
            // ポットサイズに応じて調整
            
            if (currentBet == 0 || currentBet == bigBlind)
            {
                // オープンレイズ（プリフロップで誰もレイズしていない）
                return Mathf.RoundToInt(bigBlind * 2.5f);
            }
            else
            {
                // 3ベット、4ベット（ポットの50%～75%をレイズ）
                int potRaise = Mathf.RoundToInt(pot * 0.66f);
                return Mathf.Max(currentBet * 2, potRaise);
            }
        }
        
        /// <summary>
        /// GTO戦略が有効かチェック
        /// </summary>
        public bool IsGTODataLoaded()
        {
            return gtoRanges.Count > 0;
        }
        
        /// <summary>
        /// デバッグ用：ロードされたレンジ数を取得
        /// </summary>
        public int GetLoadedRangeCount()
        {
            return gtoRanges.Count;
        }
    }
}
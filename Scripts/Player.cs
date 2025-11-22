using System.Collections.Generic;
using UnityEngine;

namespace TexasHoldem
{
    /// <summary>
    /// プレイヤークラス（改善版）
    /// チップ、手札、ベット管理を行う
    /// </summary>
    public class Player : MonoBehaviour
    {
        [Header("Player Info")]
        public string playerName;
        public int chips = 1000;
        public int currentBet = 0;
        public List<Card> hand = new List<Card>();
        
        [Header("Game State")]
        public bool isDealer = false;
        public bool hasFolded = false;
        public bool isAI = false;
        
        // UI表示用のカードコンテナ
        public Transform cardContainer;
        
        /// <summary>
        /// プレイヤーがまだゲームに参加しているか（フォールドしていないか）
        /// </summary>
        public bool isInHand => !hasFolded;
        
        /// <summary>
        /// ポジション取得（2人プレイ用）
        /// </summary>
        public string GetPosition()
        {
            if (isDealer)
                return "SB/BTN"; // ディーラー = スモールブラインド/ボタン
            else
                return "BB"; // ビッグブラインド
        }
        
        /// <summary>
        /// 手札にカードを追加
        /// </summary>
        public void AddCard(Card card)
        {
            if (card != null)
            {
                hand.Add(card);
            }
        }
        
        /// <summary>
        /// 手札とベット状態をクリア
        /// </summary>
        public void ClearHand()
        {
            hand.Clear();
            currentBet = 0;
            hasFolded = false;
        }
        
        /// <summary>
        /// 新しいラウンド用にリセット
        /// </summary>
        public void ResetForNewRound()
        {
            hand.Clear();
            currentBet = 0;
            hasFolded = false;
        }
        
        /// <summary>
        /// ベットする（チップを賭ける）
        /// </summary>
        /// <param name="amount">賭ける金額</param>
        /// <returns>ベット成功/失敗</returns>
        public bool Bet(int amount)
        {
            if (amount > chips)
            {
                Debug.LogWarning($"{playerName} doesn't have enough chips to bet {amount}");
                return false;
            }
            
            chips -= amount;
            currentBet += amount;
            return true;
        }
        
        /// <summary>
        /// ベットする（PlaceBetエイリアス - PokerGameManagerとの互換性）
        /// </summary>
        public bool PlaceBet(int amount)
        {
            return Bet(amount);
        }
        
        /// <summary>
        /// ポットを獲得（チップを受け取る）
        /// </summary>
        public void WinPot(int amount)
        {
            chips += amount;
            Debug.Log($"{playerName} won ${amount}. Total chips: ${chips}");
        }
        
        /// <summary>
        /// フォールド（ゲームから降りる）
        /// </summary>
        public void Fold()
        {
            hasFolded = true;
            Debug.Log($"{playerName} folded");
        }
        
        /// <summary>
        /// チェック可能か判定
        /// </summary>
        public bool CanCheck(int currentBet)
        {
            return this.currentBet == currentBet;
        }
        
        /// <summary>
        /// コール可能か判定
        /// </summary>
        public bool CanCall(int currentBet)
        {
            int callAmount = currentBet - this.currentBet;
            return callAmount > 0 && chips >= callAmount;
        }
        
        /// <summary>
        /// レイズ可能か判定
        /// </summary>
        public bool CanRaise(int currentBet, int minRaise)
        {
            int callAmount = currentBet - this.currentBet;
            return chips > callAmount + minRaise;
        }
        
        /// <summary>
        /// オールイン可能か判定
        /// </summary>
        public bool CanAllIn()
        {
            return chips > 0;
        }
        
        /// <summary>
        /// 残りチップを取得
        /// </summary>
        public int GetRemainingChips()
        {
            return chips;
        }
        
        /// <summary>
        /// 現在のベット額を取得
        /// </summary>
        public int GetCurrentBet()
        {
            return currentBet;
        }
        
        /// <summary>
        /// プレイヤー情報を文字列で取得（デバッグ用）
        /// </summary>
        public override string ToString()
        {
            return $"{playerName} [{GetPosition()}] - Chips: ${chips}, Bet: ${currentBet}, Folded: {hasFolded}";
        }
    }
}
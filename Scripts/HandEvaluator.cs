using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TexasHoldem
{
    public enum HandRank
    {
        HighCard = 0,
        OnePair = 1,
        TwoPair = 2,
        ThreeOfAKind = 3,
        Straight = 4,
        Flush = 5,
        FullHouse = 6,
        FourOfAKind = 7,
        StraightFlush = 8,
        RoyalFlush = 9
    }
    
    public class HandResult
    {
        public HandRank rank;
        public List<Card> bestHand;
        public List<int> rankValues; // 役を構成するカードのランク値（強い順）
        
        public HandResult(HandRank rank, List<Card> bestHand, List<int> rankValues)
        {
            this.rank = rank;
            this.bestHand = bestHand;
            this.rankValues = rankValues;
        }
    }
    
    public class HandEvaluator
    {
        public static HandResult EvaluateHand(List<Card> playerCards, List<Card> communityCards)
        {
            List<Card> allCards = new List<Card>();
            allCards.AddRange(playerCards);
            allCards.AddRange(communityCards);
            
            List<Card> bestHand = new List<Card>();
            HandRank bestRank = HandRank.HighCard;
            List<int> bestRankValues = new List<int>();
            
            // 7枚から5枚を選ぶすべての組み合わせをチェック
            var combinations = GetCombinations(allCards, 5);
            
            foreach (var combo in combinations)
            {
                var (currentRank, rankValues) = EvaluateFiveCards(combo);
                
                // より強いハンドか、同じ役でより強いカードか判定
                if (currentRank > bestRank || 
                    (currentRank == bestRank && CompareRankValues(rankValues, bestRankValues) > 0))
                {
                    bestRank = currentRank;
                    bestHand = new List<Card>(combo);
                    bestRankValues = rankValues;
                }
            }
            
            return new HandResult(bestRank, bestHand, bestRankValues);
        }
        
        private static (HandRank rank, List<int> rankValues) EvaluateFiveCards(List<Card> cards)
        {
            var sortedCards = cards.OrderByDescending(c => c.rank).ToList();
            
            bool isFlush = sortedCards.All(c => c.suit == sortedCards[0].suit);
            bool isStraight = IsStraight(sortedCards);
            
            var groups = sortedCards.GroupBy(c => c.rank)
                .OrderByDescending(g => g.Count())
                .ThenByDescending(g => g.Key)
                .ToList();
            
            // ランク値リスト（役の強さを表す数値のリスト）
            List<int> rankValues = new List<int>();
            
            // ロイヤルフラッシュ (A-K-Q-J-10 のストレートフラッシュ)
            if (isFlush && isStraight && sortedCards[0].rank == Rank.Ace && sortedCards[1].rank == Rank.King)
            {
                rankValues = sortedCards.Select(c => (int)c.rank).ToList();
                return (HandRank.RoyalFlush, rankValues);
            }
            
            // ストレートフラッシュ
            if (isFlush && isStraight)
            {
                rankValues = sortedCards.Select(c => (int)c.rank).ToList();
                return (HandRank.StraightFlush, rankValues);
            }
            
            // フォーカード
            if (groups[0].Count() == 4)
            {
                rankValues.Add((int)groups[0].Key); // 4枚のランク
                rankValues.Add((int)groups[1].Key); // キッカー
                return (HandRank.FourOfAKind, rankValues);
            }
            
            // フルハウス
            if (groups[0].Count() == 3 && groups[1].Count() == 2)
            {
                rankValues.Add((int)groups[0].Key); // 3枚のランク
                rankValues.Add((int)groups[1].Key); // 2枚のランク
                return (HandRank.FullHouse, rankValues);
            }
            
            // フラッシュ
            if (isFlush)
            {
                rankValues = sortedCards.Select(c => (int)c.rank).ToList();
                return (HandRank.Flush, rankValues);
            }
            
            // ストレート
            if (isStraight)
            {
                rankValues = sortedCards.Select(c => (int)c.rank).ToList();
                return (HandRank.Straight, rankValues);
            }
            
            // スリーカード
            if (groups[0].Count() == 3)
            {
                rankValues.Add((int)groups[0].Key); // 3枚のランク
                foreach (var g in groups.Skip(1))
                {
                    rankValues.Add((int)g.Key); // キッカー
                }
                return (HandRank.ThreeOfAKind, rankValues);
            }
            
            // ツーペア
            if (groups[0].Count() == 2 && groups[1].Count() == 2)
            {
                rankValues.Add((int)groups[0].Key); // 高いペア
                rankValues.Add((int)groups[1].Key); // 低いペア
                rankValues.Add((int)groups[2].Key); // キッカー
                return (HandRank.TwoPair, rankValues);
            }
            
            // ワンペア
            if (groups[0].Count() == 2)
            {
                rankValues.Add((int)groups[0].Key); // ペアのランク
                foreach (var g in groups.Skip(1))
                {
                    rankValues.Add((int)g.Key); // キッカー（高い順）
                }
                return (HandRank.OnePair, rankValues);
            }
            
            // ハイカード
            rankValues = sortedCards.Select(c => (int)c.rank).ToList();
            return (HandRank.HighCard, rankValues);
        }
        
        /// <summary>
        /// ランク値リストを比較
        /// 戻り値: list1 > list2 なら 1、list1 < list2 なら -1、同じなら 0
        /// </summary>
        private static int CompareRankValues(List<int> list1, List<int> list2)
        {
            int minLength = Mathf.Min(list1.Count, list2.Count);
            
            for (int i = 0; i < minLength; i++)
            {
                if (list1[i] > list2[i]) return 1;
                if (list1[i] < list2[i]) return -1;
            }
            
            return 0; // 完全に同じ
        }
        
        /// <summary>
        /// 2つのハンドを比較
        /// 戻り値: 1 = hand1の勝ち, -1 = hand2の勝ち, 0 = 引き分け
        /// </summary>
        public static int CompareHands(HandResult hand1, HandResult hand2)
        {
            // まず役のランクを比較
            if (hand1.rank > hand2.rank) return 1;
            if (hand1.rank < hand2.rank) return -1;
            
            // 役が同じ場合、ランク値を比較
            return CompareRankValues(hand1.rankValues, hand2.rankValues);
        }
        
        private static bool IsStraight(List<Card> cards)
        {
            var sorted = cards.OrderByDescending(c => c.rank).ToList();
            
            // A-2-3-4-5のストレート（ホイール）をチェック
            if (sorted[0].rank == Rank.Ace && sorted[1].rank == Rank.Five)
            {
                if (sorted[2].rank == Rank.Four && sorted[3].rank == Rank.Three && sorted[4].rank == Rank.Two)
                    return true;
            }
            
            // 通常のストレート
            for (int i = 0; i < sorted.Count - 1; i++)
            {
                if ((int)sorted[i].rank - (int)sorted[i + 1].rank != 1)
                    return false;
            }
            
            return true;
        }
        
        private static IEnumerable<List<Card>> GetCombinations(List<Card> list, int length)
        {
            if (length == 1) return list.Select(t => new List<Card> { t });
            
            return GetCombinations(list, length - 1)
                .SelectMany(t => list.Where(e => !t.Contains(e)),
                    (t1, t2) => t1.Concat(new List<Card> { t2 }).ToList());
        }
        
        public static string GetHandRankName(HandRank rank)
        {
            switch (rank)
            {
                case HandRank.RoyalFlush: return "Royal Flush";
                case HandRank.StraightFlush: return "Straight Flush";
                case HandRank.FourOfAKind: return "Four of a Kind";
                case HandRank.FullHouse: return "Full House";
                case HandRank.Flush: return "Flush";
                case HandRank.Straight: return "Straight";
                case HandRank.ThreeOfAKind: return "Three of a Kind";
                case HandRank.TwoPair: return "Two Pair";
                case HandRank.OnePair: return "One Pair";
                default: return "High Card";
            }
        }
    }
}
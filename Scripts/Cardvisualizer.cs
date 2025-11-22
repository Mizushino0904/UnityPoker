using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    /// <summary>
    /// カードの視覚表示を管理
    /// カード画像がない場合はテキストで表示
    /// </summary>
    public class CardVisualizer : MonoBehaviour
    {
        [Header("Card Prefab Settings")]
        public GameObject cardPrefab;
        public bool useCardImages = false;
        
        [Header("Card Sprites (Optional)")]
        public Sprite[] cardSprites; // 52枚のカードスプライト
        public Sprite cardBackSprite; // カード裏面
        
        [Header("Visual Settings")]
        public Vector2 cardSize = new Vector2(100, 140);
        public float cardSpacing = 10f;
        
        private PokerGameManager gameManager;
        
        void Start()
        {
            gameManager = FindObjectOfType<PokerGameManager>();
            
            // カードプレハブがない場合は作成
            if (cardPrefab == null)
            {
                CreateCardPrefab();
            }
        }
        
        void CreateCardPrefab()
        {
            cardPrefab = new GameObject("CardPrefab");
            
            // 背景
            Image bgImage = cardPrefab.AddComponent<Image>();
            bgImage.color = Color.white;
            
            RectTransform rect = cardPrefab.GetComponent<RectTransform>();
            rect.sizeDelta = cardSize;
            
            // Layout Element を追加してサイズを固定
            LayoutElement layoutElement = cardPrefab.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = cardSize.x;
            layoutElement.preferredHeight = cardSize.y;
            layoutElement.minWidth = cardSize.x;
            layoutElement.minHeight = cardSize.y;
            
            // 枠線
            Outline outline = cardPrefab.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2, 2);
            
            // カード番号表示（左上）
            GameObject rankObj = new GameObject("Rank");
            rankObj.transform.SetParent(cardPrefab.transform, false);
            
            TextMeshProUGUI rankText = rankObj.AddComponent<TextMeshProUGUI>();
            rankText.fontSize = 28;
            rankText.fontStyle = FontStyles.Bold;
            rankText.alignment = TextAlignmentOptions.Center;
            
            RectTransform rankRect = rankObj.GetComponent<RectTransform>();
            rankRect.anchorMin = new Vector2(0, 0.7f);
            rankRect.anchorMax = new Vector2(0.5f, 1f);
            rankRect.sizeDelta = Vector2.zero;
            
            // マーク表示（中央）
            GameObject suitObj = new GameObject("Suit");
            suitObj.transform.SetParent(cardPrefab.transform, false);
            
            TextMeshProUGUI suitText = suitObj.AddComponent<TextMeshProUGUI>();
            suitText.fontSize = 48;
            suitText.alignment = TextAlignmentOptions.Center;
            
            RectTransform suitRect = suitObj.GetComponent<RectTransform>();
            suitRect.anchorMin = new Vector2(0.2f, 0.3f);
            suitRect.anchorMax = new Vector2(0.8f, 0.7f);
            suitRect.sizeDelta = Vector2.zero;
            
            // カード番号表示（右下）
            GameObject rankObj2 = new GameObject("Rank2");
            rankObj2.transform.SetParent(cardPrefab.transform, false);
            
            TextMeshProUGUI rankText2 = rankObj2.AddComponent<TextMeshProUGUI>();
            rankText2.fontSize = 28;
            rankText2.fontStyle = FontStyles.Bold;
            rankText2.alignment = TextAlignmentOptions.Center;
            
            RectTransform rankRect2 = rankObj2.GetComponent<RectTransform>();
            rankRect2.anchorMin = new Vector2(0.5f, 0);
            rankRect2.anchorMax = new Vector2(1f, 0.3f);
            rankRect2.sizeDelta = Vector2.zero;
            rankRect2.rotation = Quaternion.Euler(0, 0, 180);
        }
        
        public GameObject CreateCardVisual(Card card, Transform parent, bool faceDown = false)
        {
            if (cardPrefab == null)
            {
                CreateCardPrefab();
            }
            
            GameObject cardObj = Instantiate(cardPrefab, parent);
            cardObj.name = faceDown ? "CardBack" : card.GetCardName();
            
            // サイズを確実に設定
            RectTransform rectTransform = cardObj.GetComponent<RectTransform>();
            rectTransform.sizeDelta = cardSize;
            
            // LayoutElementを確実に設定
            LayoutElement layoutElement = cardObj.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = cardObj.AddComponent<LayoutElement>();
            }
            layoutElement.preferredWidth = cardSize.x;
            layoutElement.preferredHeight = cardSize.y;
            layoutElement.minWidth = cardSize.x;
            layoutElement.minHeight = cardSize.y;
            
            if (faceDown)
            {
                // 裏向きカード
                Image bgImage = cardObj.GetComponent<Image>();
                bgImage.color = new Color(0.2f, 0.2f, 0.8f, 1f);
                
                // テキストを隠す
                foreach (Transform child in cardObj.transform)
                {
                    child.gameObject.SetActive(false);
                }
            }
            else
            {
                // 表向きカード
                UpdateCardVisual(cardObj, card);
            }
            
            return cardObj;
        }
        
        void UpdateCardVisual(GameObject cardObj, Card card)
        {
            // 背景色を設定
            Image bgImage = cardObj.GetComponent<Image>();
            bgImage.color = Color.white;
            
            // ランクとスートの色
            Color cardColor = (card.suit == Suit.Hearts || card.suit == Suit.Diamonds) 
                ? new Color(0.9f, 0.1f, 0.1f, 1f) 
                : Color.black;
            
            // ランク表示を更新
            TextMeshProUGUI[] rankTexts = cardObj.GetComponentsInChildren<TextMeshProUGUI>();
            string rankStr = GetRankString(card.rank);
            
            foreach (var rankText in rankTexts)
            {
                if (rankText.gameObject.name.Contains("Rank"))
                {
                    rankText.text = rankStr;
                    rankText.color = cardColor;
                }
                else if (rankText.gameObject.name.Contains("Suit"))
                {
                    rankText.text = GetSuitSymbol(card.suit);
                    rankText.color = cardColor;
                }
            }
        }
        
        string GetRankString(Rank rank)
        {
            switch (rank)
            {
                case Rank.Jack: return "J";
                case Rank.Queen: return "Q";
                case Rank.King: return "K";
                case Rank.Ace: return "A";
                default: return ((int)rank).ToString();
            }
        }
        
        string GetSuitSymbol(Suit suit)
        {
            switch (suit)
            {
                case Suit.Hearts: return "♥";
                case Suit.Diamonds: return "♦";
                case Suit.Clubs: return "♣";
                case Suit.Spades: return "♠";
                default: return "";
            }
        }
        
        public void ClearCards(Transform container)
        {
            if (container == null) return;
            
            foreach (Transform child in container)
            {
                Destroy(child.gameObject);
            }
        }
        
        public void DisplayPlayerCards(Player player, Transform container, bool faceDown = false)
        {
            if (container == null) return;
            
            // Horizontal Layout Groupを自動追加（なければ）
            EnsureLayoutGroup(container);
            
            ClearCards(container);
            
            foreach (Card card in player.hand)
            {
                CreateCardVisual(card, container, faceDown);
            }
        }
        
        void EnsureLayoutGroup(Transform container)
        {
            HorizontalLayoutGroup layout = container.GetComponent<HorizontalLayoutGroup>();
            if (layout == null)
            {
                layout = container.gameObject.AddComponent<HorizontalLayoutGroup>();
            }
            
            // レイアウト設定
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childScaleWidth = false;
            layout.childScaleHeight = false;
        }
        
        public void DisplayCommunityCards(PokerGameManager manager)
        {
            if (manager.communityCardsContainer == null) return;
            
            // Horizontal Layout Groupを自動追加（なければ）
            EnsureLayoutGroup(manager.communityCardsContainer);
            
            ClearCards(manager.communityCardsContainer);
            
            foreach (Card card in manager.communityCards)
            {
                CreateCardVisual(card, manager.communityCardsContainer, false);
            }
        }
    }
}
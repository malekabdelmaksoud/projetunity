using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARAdventure
{
    public class WorldSelectionManager : MonoBehaviour
    {
        [Header("UI References")]
        public Transform cardsContainer;
        public GameObject worldCardPrefab;
        public TMP_Text selectedSummaryText;
        public MainMenuController menuController;

        private readonly List<WorldCardView> _cards = new List<WorldCardView>();

        private class WorldCardView
        {
            public WorldData data;
            public Image borderImage;
            public TMP_Text selectBtnText;
            public Image selectBtnImage;
        }

        public void PopulateWorlds()
        {
            if (cardsContainer == null) return;
            var db = GameManager.Instance.database;
            if (db == null) return;

            for (int i = cardsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(cardsContainer.GetChild(i).gameObject);
            }
            _cards.Clear();

            foreach (var world in db.worlds)
            {
                if (world == null) continue;
                CreateCard(world);
            }

            RefreshSelectionVisuals();
        }

        private void CreateCard(WorldData world)
        {
            GameObject cardObj;
            if (worldCardPrefab != null)
            {
                cardObj = Instantiate(worldCardPrefab, cardsContainer, false);
            }
            else
            {
                cardObj = BuildRuntimeCard(world);
            }

            cardObj.name = $"WorldCard_{world.worldId}";
            var borderImg = cardObj.GetComponent<Image>();
            var previewImg = cardObj.transform.Find("PreviewImage")?.GetComponent<Image>();
            var titleTxt = cardObj.transform.Find("TitleText")?.GetComponent<TMP_Text>();
            var descTxt = cardObj.transform.Find("DescText")?.GetComponent<TMP_Text>();
            var objTxt = cardObj.transform.Find("ObjectiveBadge/Text")?.GetComponent<TMP_Text>();
            var selectBtn = cardObj.transform.Find("SelectButton")?.GetComponent<Button>();
            var selectBtnTxt = selectBtn != null ? selectBtn.GetComponentInChildren<TMP_Text>() : null;
            var selectBtnImg = selectBtn != null ? selectBtn.GetComponent<Image>() : null;

            if (previewImg != null && world.previewSprite != null)
            {
                previewImg.sprite = world.previewSprite;
                previewImg.color = Color.white;
            }
            else if (previewImg != null)
            {
                previewImg.color = world.accentColor;
            }

            if (titleTxt != null) titleTxt.text = world.worldName;
            if (descTxt != null) descTxt.text = world.description;
            if (objTxt != null) objTxt.text = world.objectiveTitle;

            if (selectBtn != null)
            {
                WorldData captured = world;
                selectBtn.onClick.RemoveAllListeners();
                selectBtn.onClick.AddListener(() => OnSelectWorld(captured));
            }

            _cards.Add(new WorldCardView
            {
                data = world,
                borderImage = borderImg,
                selectBtnText = selectBtnTxt,
                selectBtnImage = selectBtnImg
            });
        }

        private GameObject BuildRuntimeCard(WorldData world)
        {
            var card = new GameObject("WorldCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(cardsContainer, false);
            var bg = card.GetComponent<Image>();
            bg.color = new Color(0.11f, 0.14f, 0.21f, 0.95f);

            var preview = new GameObject("PreviewImage", typeof(RectTransform), typeof(Image));
            preview.transform.SetParent(card.transform, false);
            var pRect = preview.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.05f, 0.45f);
            pRect.anchorMax = new Vector2(0.95f, 0.95f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;

            var title = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            title.transform.SetParent(card.transform, false);
            var tTmp = title.GetComponent<TextMeshProUGUI>();
            tTmp.fontSize = 24;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.color = Color.white;
            var tRect = tTmp.rectTransform;
            tRect.anchorMin = new Vector2(0.06f, 0.33f);
            tRect.anchorMax = new Vector2(0.94f, 0.44f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            var desc = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
            desc.transform.SetParent(card.transform, false);
            var dTmp = desc.GetComponent<TextMeshProUGUI>();
            dTmp.fontSize = 15;
            dTmp.color = new Color(0.78f, 0.83f, 0.9f);
            var dRect = dTmp.rectTransform;
            dRect.anchorMin = new Vector2(0.06f, 0.16f);
            dRect.anchorMax = new Vector2(0.94f, 0.33f);
            dRect.offsetMin = Vector2.zero;
            dRect.offsetMax = Vector2.zero;

            var btnGo = new GameObject("SelectButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonEffects));
            btnGo.transform.SetParent(card.transform, false);
            var bRect = btnGo.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.1f, 0.04f);
            bRect.anchorMax = new Vector2(0.9f, 0.14f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;

            var bTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            bTxtGo.transform.SetParent(btnGo.transform, false);
            var bTmp = bTxtGo.GetComponent<TextMeshProUGUI>();
            bTmp.fontSize = 18;
            bTmp.fontStyle = FontStyles.Bold;
            bTmp.alignment = TextAlignmentOptions.Center;
            bTmp.color = Color.white;
            var btRect = bTmp.rectTransform;
            btRect.anchorMin = Vector2.zero;
            btRect.anchorMax = Vector2.one;
            btRect.offsetMin = Vector2.zero;
            btRect.offsetMax = Vector2.zero;

            return card;
        }

        private void OnSelectWorld(WorldData world)
        {
            GameManager.Instance.SelectWorld(world);
            if (AudioManager.HasInstance) AudioManager.Instance.PlayUIClick();
            RefreshSelectionVisuals();
            if (menuController != null) menuController.RefreshHeaderSummary();
        }

        public void RefreshSelectionVisuals()
        {
            var selected = GameManager.Instance.SelectedWorld;
            foreach (var c in _cards)
            {
                bool isSel = selected != null && c.data != null && c.data.worldId == selected.worldId;
                if (c.borderImage != null)
                {
                    c.borderImage.color = isSel
                        ? new Color(0.14f, 0.25f, 0.35f, 0.98f)
                        : new Color(0.09f, 0.12f, 0.18f, 0.94f);
                }
                if (c.selectBtnImage != null)
                {
                    c.selectBtnImage.color = isSel
                        ? new Color(0.15f, 0.72f, 0.45f, 1f)
                        : new Color(0.18f, 0.52f, 0.88f, 1f);
                }
                if (c.selectBtnText != null)
                {
                    c.selectBtnText.text = isSel ? "SELECTED" : "SELECT WORLD";
                }
            }

            if (selectedSummaryText != null && selected != null)
            {
                selectedSummaryText.text = $"Selected World: <b>{selected.worldName}</b>  |  Objective: {selected.objectiveTitle}";
            }
        }
    }
}

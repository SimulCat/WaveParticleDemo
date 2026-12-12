
using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace QuantumScatter
{
    public class InfoList : MonoBehaviour
    {
        [SerializeField] private ToggleGroup toggleGroup;
        [SerializeField] private Button closeButton;
        [SerializeField] private Toggle openToggle;
        [SerializeField] int languageIndex = 0;
        [SerializeField] private bool growShrink = true;
        [SerializeField] Vector2 panelSize = Vector2.one;
        [SerializeField] Vector2 shrinkSize = Vector2.one;
        [SerializeField] int alignHorizontal;
        [SerializeField] bool showHideContentPanel = true;

        [SerializeField] RectTransform contentPanelRect;
        [SerializeField] TextMeshProUGUI contentText;
        [SerializeField] InfoText[] pages = null;

        bool hasClose = false;

        [SerializeField] string[] defaultTexts;

        public int LanguageIndex
        {
            get => languageIndex;
            set
            {
                languageIndex = value;
                if (pages != null && pages.Length > 0)
                {
                    foreach (var page in pages)
                    {
                        if (page != null)
                            page.LanguageIndex = languageIndex;
                    }
                }
                UpdatePage();
            }
        }

        private string defaultText
        {
            get
            {
                if (defaultTexts == null || defaultTexts.Length <= 0)
                    return "";
                if (languageIndex >= defaultTexts.Length || defaultTexts[languageIndex] == null)
                    return defaultTexts[0];
                return defaultTexts[languageIndex];
            }
        }

        private void UpdatePage()
        {
            if (contentText != null)
            {
                if (Show)
                {
                    if (Mode >= 0)
                    {
                        string title = "";
                        if (pages[mode] != null)
                        {
                            title = pages[mode].PageTitle;
                            contentText.text = string.Format("<align=center><b>{0}</b></align>\n{1}", title, pages[mode].PageBody);
                        }
                        else
                            contentText.text = "";
                    }
                }
                else
                    contentText.text = defaultText;
            }
            if (showHideContentPanel && contentPanelRect != null)
            {
                if (hasClose)
                    closeButton.gameObject.SetActive(show);
                if (growShrink)
                {
                    Vector2 newSize = show ? panelSize : shrinkSize;
                    Vector2 shrinkDelta = show ? Vector2.zero : (panelSize - shrinkSize) * 0.5f;
                    Vector3 newPosition = new Vector3(alignHorizontal * shrinkDelta.x, -shrinkDelta.y, 0);
                    bool validSize = (newSize.x > 0) && (newSize.y > 0);
                    if (validSize)
                    {
                        contentPanelRect.sizeDelta = newSize;
                        contentPanelRect.localPosition = newPosition;
                    }
                    contentPanelRect.gameObject.SetActive(validSize);
                }
                else
                {
                    contentPanelRect.gameObject.SetActive(show);
                }
            }
        }
        public void onBtnClose()
        {
            Show = false;
        }

        public void onSelectPage(int selectIndex, bool isOn)
        {
            if (!isOn)
            {
                if (toggleGroup != null && toggleGroup.AnyTogglesOn())
                    return;
                selectIndex = -1;
            }
            Mode = selectIndex;
            Show = mode >= 0;
        }

        [SerializeField]
        private bool show = false;

        private bool showing = false;
        public bool Show
        {
            get => show;
            set
            {
                show = value;
                if (showing != value)
                {
                    UpdatePage();
                    showing = value;
                    if (openToggle != null)
                        openToggle.SetIsOnWithoutNotify(value);
                    if (!showing && toggleGroup != null)
                        toggleGroup.SetAllTogglesOff(false);
                }
            }
        }

        [SerializeField]
        private int mode = -1;
        public int Mode
        {
            get => mode;
            set
            {
                mode = value;
                UpdatePage();
            }
        }

        private void Awake()
        {
            if (toggleGroup == null)
                toggleGroup = gameObject.GetComponent<ToggleGroup>();
            if (toggleGroup != null)
            {
                toggleGroup.allowSwitchOff = true;
            }
            hasClose = closeButton != null && closeButton.gameObject.activeSelf;
            if (contentPanelRect != null && panelSize == Vector2.zero)
                panelSize = contentPanelRect.sizeDelta;
            if (growShrink)
                growShrink = (shrinkSize.x * shrinkSize.y) > 0;
            if (pages == null || pages.Length < 1)
                pages = GetComponentsInChildren<InfoText>();
        }
        void Start()
        {
            if (hasClose && closeButton != null)
            {
                closeButton.onClick.AddListener(onBtnClose);
            }
            if (pages != null)
            {
                for (int i=0; i < pages.Length; i++)
                {
                    if (pages[i] != null)
                    {
                        pages[i].infoList = this;
                        pages[i].infoIndex = i;
                    }
                }
            }
            UpdatePage();
        }
    }
}
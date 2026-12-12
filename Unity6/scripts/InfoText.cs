using UnityEngine;
using UnityEngine.UI;

namespace QuantumScatter
{
    public class InfoText : MonoBehaviour
    {
        [SerializeField] string[] pageTitles;
        [SerializeField, TextArea] string[] pageBodies;
        [SerializeField] private int languageIndex = 0;

        [SerializeField] public InfoList infoList;
        [SerializeField] public int infoIndex;

        private Toggle toggle;
        public int LanguageIndex
        {
            get => languageIndex;
            set => languageIndex = value;
        }
        public string PageTitle
        {
            get
            {
                if (pageTitles == null)
                    return "";
                if (languageIndex >= pageTitles.Length || string.IsNullOrEmpty(pageTitles[languageIndex]))
                    return pageTitles[0];
                return pageTitles[languageIndex];
            }
        }
        public string PageBody
        {
            get
            {
                if (pageBodies == null)
                    return "";
                if (languageIndex >= pageBodies.Length || string.IsNullOrEmpty(pageBodies[languageIndex]))
                    return pageBodies[0];
                return pageBodies[languageIndex];
            }
        }

        private void Start()
        {
            if (pageTitles == null || pageTitles.Length < 1)
            {
                pageTitles = new string[1];
                pageTitles[0] = gameObject.name;
            }
            if (pageBodies == null || pageBodies.Length < 1)
            {
                pageBodies = new string[1];
                pageBodies[0] = "Description for: " + gameObject.name;
            }
        }
        public void onToggle(bool value)
        {
            if (toggle != null && infoList != null)
            {
                infoList.onSelectPage(infoIndex, toggle.isOn);
            }
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (toggle == null) 
            {
                toggle = GetComponent<Toggle>();
            }
        }
#endif
        private void Awake()
        {
            if (toggle == null)
            {
                toggle = GetComponent<Toggle>();
            }
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(onToggle);
            }
            //toggle.onValueChanged.AddListener((bool value) => onToggle());
        }
    }
}
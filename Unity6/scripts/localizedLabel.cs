
using TMPro;
using UnityEngine;

namespace QuantumScatter 
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedLabel : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI myText;
        [SerializeField]//,FieldChangeCallback(nameof(LanguageIndex))]
        private int languageIndex = 0;

        [SerializeField,Multiline] string[] texts;
        private int currentIndex = -1;
        public int LanguageIndex
        {
            get => languageIndex;
            set
            {
                languageIndex = value;
                if (myText == null || texts == null)
                    return;
                if (currentIndex != languageIndex)
                {
                    currentIndex = value;
                    if (value >= texts.Length)
                        currentIndex = 0;
                    if (texts[currentIndex] != null)
                        myText.text = texts[currentIndex];
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (myText== null)
                myText = GetComponent<TextMeshProUGUI>();
        }
#endif

        private void Awake()
        {
            if (myText == null)
                myText = GetComponent<TextMeshProUGUI>();
        }
        void Start()
        {
            if (texts == null || texts.Length <= 0)
            {
                texts = new string[1];
                texts[0] = myText != null ? myText.text : "";
            }
            LanguageIndex = 0;
        }
    }
}
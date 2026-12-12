using UnityEngine;
using UnityEngine.UI;

namespace QuantumScatter
{
    public class LocalizedGroup : MonoBehaviour
    {
        [SerializeField]//,FieldChangeCallback(nameof(LanguageIndex))]
        private int languageIndex = 0;

        private int currentLanguage = -1;

        [SerializeField]//,FieldChangeCallback(nameof(ToggleIndex))]
        private int toggleIndex = -1;
        [SerializeField] 
        Toggle[] toggles = null;
        
        [SerializeField]
        LocalizedLabel[] localizedLabels = null;

        [SerializeField]
        LocalizedGroup[] localizationClients = null;
        [SerializeField]
        InfoList[] infoLists = null;
        public void onToggle(bool value)
        {
            if (!value)
                return;
            int index = 0;
            if (toggles != null && toggles.Length > 0)
            {
                for (int i = 0; i < toggles.Length; i++)
                {
                    if (toggles[i] != null && toggles[i].isOn)
                    {
                        index = i;
                        break;
                    }
                }
            }
            ToggleIndex = index;
        }
        public int ToggleIndex
        {
            get => toggleIndex;
            set
            {
                toggleIndex = value;
                if (languageIndex != toggleIndex)
                    LanguageIndex = toggleIndex;
            }
        }

        public int LanguageIndex
        {
            get => languageIndex;
            set
            {
                languageIndex = value;
                if (currentLanguage != languageIndex)
                {
                    //Debug.Log(gameObject.name + " Group LanguageIndex:" + languageIndex);
                    currentLanguage = languageIndex;
                    if (localizedLabels != null && localizedLabels.Length > 0)
                    {
                        LocalizedLabel text = null;
                        for (int i =0; i < localizedLabels.Length; i++)
                        {
                            text = localizedLabels[i];
                            if (text != null)
                            {
                               // Debug.Log(text.gameObject.name + " Text["+ i.ToString() +"]");
                                text.LanguageIndex = languageIndex;
                            }
                        }
                    }
                    if (localizationClients != null && localizationClients.Length > 0)
                    {
                        foreach (var client in localizationClients)
                        {
                            if (client != null)
                            {
                               // Debug.Log(client.gameObject.name + " Client LangIdx:" + languageIndex);
                                client.LanguageIndex = languageIndex;
                            }
                        }
                    }
                    if (infoLists != null)
                    {
                        // Debug.Log(infoList.gameObject.name + " Info LangIdx:" + languageIndex);
                        foreach (var info in infoLists)
                        {
                            if (info != null) { info.LanguageIndex = languageIndex; }
                        }
                    }
                }
            }
        }
    }
}

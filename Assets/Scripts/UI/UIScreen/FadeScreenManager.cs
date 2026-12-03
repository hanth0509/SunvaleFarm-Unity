using UnityEngine;
using UnityEngine.UI;
using Utilities;

namespace UI.UIScreen
{
    /// <summary>
    /// Manage to fade the screen
    /// </summary>
    public class FadeScreenManager : Singleton<FadeScreenManager>
    {
        [Tooltip("Fade Panel reference")]
        [SerializeField] private FadePanel fadePanel;
        [Tooltip("Loading Panel reference")]
        [SerializeField] private GameObject loadingPanel;

        public FadePanel FadePanel { get { return fadePanel; } }
        protected override void AwakeSingleton()
        {
            if(fadePanel == null)
            {
                fadePanel = transform.GetComponentInChildren<FadePanel>();
            }
        }

        public void Loading(bool v)
        {
            if (v)
            {
                loadingPanel.gameObject.SetActive(v);
            }
            else
                loadingPanel.gameObject.SetActive(v);
        }
    }
}

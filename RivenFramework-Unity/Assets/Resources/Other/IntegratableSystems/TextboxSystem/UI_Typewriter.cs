//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//
//====================================================================================================================//

using System.Collections;
using RivenFramework;
using TMPro;
using UnityEngine;

    [RequireComponent(typeof(TMP_Text))]
    public class UI_Typewriter : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Tooltip("Used when there's no textbox manager to copy the speed from")]
        [SerializeField] private float fallbackDelay = 0.03f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private TMP_Text label;
        private string text = "";
        private bool isShown;
        private Coroutine typing;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void SetText(string _text)
        {
            text = _text ?? "";
            if (isShown) Restart();
        }

        public void Show()
        {
            if (isShown) return;
            isShown = true;
            Restart();
        }

        public void Hide()
        {
            isShown = false;
            Stop();
            GetLabel().maxVisibleCharacters = 0;
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private TMP_Text GetLabel()
        {
            if (!label) label = GetComponent<TMP_Text>();
            return label;
        }

        private void Stop()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
        }

        private void Restart()
        {
            Stop();
            typing = StartCoroutine(Type());
        }

        private void OnDisable()
        {
            typing = null;
            isShown = false;
        }

        private IEnumerator Type()
        {
            var textLabel = GetLabel();
            textLabel.text = text;
            textLabel.maxVisibleCharacters = 0;
            textLabel.ForceMeshUpdate();

            var textbox = GameInstance.Get<GI_TextboxManager>();
            var delay = textbox != null ? textbox.normalTextTypeDelay : fallbackDelay;

            var total = textLabel.textInfo.characterCount;
            for (var shown = 1; shown <= total; shown++)
            {
                textLabel.maxVisibleCharacters = shown;
                yield return new WaitForSeconds(delay);
            }

            textLabel.maxVisibleCharacters = int.MaxValue;
            typing = null;
        }
        #endregion
        #endregion
    }

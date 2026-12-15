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

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WB_Battle_PartyShelf : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        public TMP_Text name;
        public Image portrait;
        public TMP_Text hp; // "HP {character.currentStats.hp}/{character.currentStats.hpmax}"
        public TMP_Text sp; // "SP {character.currentStats.sp}/{character.currentStats.spmax}"

        public Image border; // recolored to whatever the characters selected action is
        public Image backgroundGradient; // recolored to whatever the characters selected action is

        public PartyMember member { get; private set; }
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //

        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //

        #endregion

        #endregion

        #region====================================( Functions )====================================================== //

        #region----------------( Inherited )-------------------------------------------------------------------------- //

        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //
        public void Bind(PartyMember _member)
        {
            member = _member;
            name.text = member.DisplayName;
            portrait.sprite = member.Icon;
            Refresh();
        }

        public void Refresh()
        {
            hp.text = $"HP {member.currentStats.health}/{member.data.stats.health}";
            // sp once the stats exist
        }

        public void SetActionColor(Color _color)
        {
            border.color = _color;
            backgroundGradient.color = _color;
        }
        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //

        #endregion

        #endregion
    }

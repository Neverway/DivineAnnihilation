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

using RivenFramework;
using UnityEngine;

    public class TDPawnStats : PawnStats
    {
        public override object Clone()
        {
            return MemberwiseClone();
        }

        public string name;
        public int spiritPower;
        public Sprite portraitIcon;
    }

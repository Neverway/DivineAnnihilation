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

using System;
using RivenFramework;
using UnityEngine;

[Serializable]
    public class TDPawnStats : PawnStats
    {
        public override object Clone()
        {
            return MemberwiseClone();
        }

        public float spiritPower;
        public bool shareSpiritPowerWithParty;
        
        [Header("Movement")]
        public float moveSpeed = 6f;
        public float acceleration = 60f;
        public float deceleration = 90f;
    }

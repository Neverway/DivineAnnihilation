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

        [Header("DA Stats")]
        public float spiritPower;
        public bool shareSpiritPowerWithParty;
        public float scorchedHealth;
        
        [Header("Movement")]
        public float moveSpeed = 6f;
        public float acceleration = 60f;
        public float deceleration = 90f;
    }

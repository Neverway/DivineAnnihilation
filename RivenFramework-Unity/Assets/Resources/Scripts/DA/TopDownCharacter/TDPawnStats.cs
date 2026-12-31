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

        // HP - Hit points
        // SHP - Scorched hit points
        // SP - Spirit power
        // ADEF - Active defense
        // PDEF - Passive defense
        
        [Header("DA Stats")]
        public float scorchedHealth;
        public float spiritPower;
        public float activeDefense;
        public float passiveDefense;
        public bool shareSpiritPowerWithParty;
        
        [Header("Movement")]
        public float moveSpeed = 6f;
        public float acceleration = 60f;
        public float deceleration = 90f;
    }

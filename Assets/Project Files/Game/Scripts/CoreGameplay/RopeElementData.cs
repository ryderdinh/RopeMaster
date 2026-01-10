using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rope Element Data - chứa toàn bộ data của 1 rope group
/// Dùng để save/load levels
/// </summary>
[Serializable]
public class RopeElementData
{
    [Header("Peg Positions - Grid Coordinates")]
    public int climberXCoord;  // Peg 1 X
    public int climberYCoord;  // Peg 1 Y
    
    public int flagXCoord;     // Peg 2 X
    public int flagYCoord;     // Peg 2 Y
    
    public int threeXCoord;    // Peg 3 X (optional)
    public int threeYCoord;    // Peg 3 Y (optional)
    
    [Header("Peg UIDs - Grid System")]
    public int g1Uid;  // Peg 1 Grid UID
    public int g2Uid;  // Peg 2 Grid UID
    public int g3Uid;  // Peg 3 Grid UID (optional)
    
    [Header("Peg Properties")]
    public bool fixed1;  // Peg 1 có fixed không
    public bool fixed2;  // Peg 2 có fixed không
    public bool fixed3;  // Peg 3 có fixed không
    
    public int cType1;   // Peg 1 climber type
    public int cType2;   // Peg 2 climber type
    public int cType3;   // Peg 3 climber type
    
    [Header("Rope Configuration")]
    public bool isThreeClimber;  // Có 3 pegs không (2 ropes)
    public int lengthId;         // Rope length category
    public int materialType;     // Material/color type
    
    [Header("Rope Shape Data")]
    public List<Vector3> particlePositionsData;   // Rope 1 particle positions
    public List<Vector3> particlePositionsData2;  // Rope 2 particle positions (if 3-peg)
    
    [Header("Key System")]
    public List<KeyInfo> keys;  // Keys để unlock
}

/// <summary>
/// Key Info - unlock mechanism
/// </summary>
[Serializable]
public class KeyInfo
{
    public int keyId;
    public int lockId;
    public Vector3 position;
    public bool isCollected;
}
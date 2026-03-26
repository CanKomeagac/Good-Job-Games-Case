using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GJGCase/Level Data")]
public sealed class LevelData : ScriptableObject
{

    public BoardConfig config = new BoardConfig(8, 8, 6, 4, 7, 9);


    public int moves = 20;


    public List<Vector2Int> balloonCells = new List<Vector2Int>();


    public bool useInitialCells = false;


    public int[] initialCells;
    

    public bool goalIsBalloons = true;

    
    
}
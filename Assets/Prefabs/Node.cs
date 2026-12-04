using UnityEngine;

public class Node
{
    // tile position
    public int gridX; 
    public int gridY; 
    public Vector3 worldPosition;

    public bool isWall;

    // A* Costs
    public int gCost; // distance from the starting tile
    public int hCost; // distance to the target tile

    // Breadcrumb Trail
    public Node parent; // the tile that led us to this one, so we can trace the path back

    // this is a "Constructor" for the tile
    public Node(bool _isWall, Vector3 _worldPos, int _gridX, int _gridY)
    {
        isWall = _isWall;
        worldPosition = _worldPos;
        gridX = _gridX;
        gridY = _gridY;
    }

    // fCost is always G + H
    public int fCost
    {
        get { return gCost + hCost; }
    }
}

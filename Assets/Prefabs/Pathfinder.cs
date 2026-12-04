using System.Collections.Generic;
using UnityEngine;

public class Pathfinder : MonoBehaviour
{
    // the invisible mathematical grid
    Node[,] grid;
    
    int gridSizeX;
    int gridSizeY;

    // telling the script what a "Wall" is so it can avoid them
    public LayerMask wallLayer;

    // 1: BUILDING THE GRID
    // We call this from the GameManager right after the level is generated
    public void InitializeGrid(int width, int height)
    {
        gridSizeX = width;
        gridSizeY = height;

        grid = new Node[gridSizeX, gridSizeY];

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector3 worldPos = new Vector3(x, y, 0);

                // we draw a tiny invisible circle at this coordinate; if it hits a Wall, we mark it true
                bool isWall = Physics2D.OverlapCircle(worldPos, 0.4f, wallLayer);

                grid[x, y] = new Node(isWall, worldPos, x, y);
            }
        }
    }

    // 2: THE A* ALGORITHM
    public List<Vector3> FindPath(Vector3 startPos, Vector3 targetPos)
    {
        if (grid == null) return null;

        int startX = Mathf.Clamp(Mathf.RoundToInt(startPos.x), 0, gridSizeX - 1);
        int startY = Mathf.Clamp(Mathf.RoundToInt(startPos.y), 0, gridSizeY - 1);
        int targetX = Mathf.Clamp(Mathf.RoundToInt(targetPos.x), 0, gridSizeX - 1);
        int targetY = Mathf.Clamp(Mathf.RoundToInt(targetPos.y), 0, gridSizeY - 1);

        Node startNode = grid[startX, startY];
        Node targetNode = grid[targetX, targetY];

        startNode.gCost = 0;
        startNode.parent = null;

        List<Node> openList = new List<Node>();
        HashSet<Node> closedList = new HashSet<Node>();

        openList.Add(startNode);

        while (openList.Count > 0)
        {
            // looking for the node with the lowest F-Cost
            Node currentNode = openList[0];
            for (int i = 1; i < openList.Count; i++)
            {
                if (openList[i].fCost < currentNode.fCost || (openList[i].fCost == currentNode.fCost && openList[i].hCost < currentNode.hCost))
                {
                    currentNode = openList[i];
                }
            }

            openList.Remove(currentNode);
            closedList.Add(currentNode);

            // if the player is found we trace the path back
            if (currentNode == targetNode)
            {
                return RetracePath(startNode, targetNode);
            }

            // check the 4 neighbors (Up, Down, Left, Right)
            foreach (Node neighbor in GetNeighbors(currentNode))
            {
                if (neighbor.isWall || closedList.Contains(neighbor)) continue;

                int newCostToNeighbor = currentNode.gCost + GetDistance(currentNode, neighbor);

                if (newCostToNeighbor < neighbor.gCost || !openList.Contains(neighbor))
                {
                    neighbor.gCost = newCostToNeighbor;
                    neighbor.hCost = GetDistance(neighbor, targetNode);
                    neighbor.parent = currentNode; // leave a breadcrumb

                    if (!openList.Contains(neighbor))
                        openList.Add(neighbor);
                }
            }
        }
        return null; // no path found (player is blocked off completely)
    }

    // HELPER FUNCTIONS

    // follows the breadcrumbs backward from the player to the enemy
    List<Vector3> RetracePath(Node startNode, Node endNode)
    {
        List<Vector3> path = new List<Vector3>();
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode.worldPosition);
            currentNode = currentNode.parent;
        }
        path.Reverse(); // flip it so it goes FROM enemy TO player
        return path;
    }

    // grabs the 4 tiles around the current one
    List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

        int[] dx = { 0, 0, -1, 1 };
        int[] dy = { 1, -1, 0, 0 };

        for (int i = 0; i < 4; i++)
        {
            int checkX = node.gridX + dx[i];
            int checkY = node.gridY + dy[i];

            // make sure the neighbor isn't outside the 20x20 map boundaries
            if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
            {
                neighbors.Add(grid[checkX, checkY]);
            }
        }
        return neighbors;
    }

    // calculates the "Manhattan Distance" (counting squares, no diagonals)
    int GetDistance(Node nodeA, Node nodeB)
    {
        int dstX = Mathf.Abs(nodeA.gridX - nodeB.gridX);
        int dstY = Mathf.Abs(nodeA.gridY - nodeB.gridY);
        return dstX + dstY;
    }
}
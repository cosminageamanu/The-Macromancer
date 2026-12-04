using System.Collections.Generic;
using UnityEngine;

public class BSPDungeonGenerator : MonoBehaviour {
    [Header("Dungeon Settings")]
    public int boardWidth = 50;
    public int boardHeight = 50;
    public int minNodeSize = 10; // smallest allowable slice
    public int minRoomSize = 4;  // smallest allowable room inside a slice

    // 0 = Wall, 1 = Floor
    public int[,] GenerateMap() {
        int[,] grid = new int[boardWidth, boardHeight];

        // create the root node covering the entire map
        BSPNode rootNode = new BSPNode(new RectInt(0, 0, boardWidth, boardHeight));

        // build the Tree
        List<BSPNode> nodes = new List<BSPNode> { rootNode };
        bool didSplit = true;

        while (didSplit) {
            didSplit = false;
            List<BSPNode> newNodes = new List<BSPNode>();

            foreach (BSPNode node in nodes) {
                if (node.leftChild == null && node.rightChild == null) {
                    if (node.Split(minNodeSize)) {
                        newNodes.Add(node.leftChild);
                        newNodes.Add(node.rightChild);
                        didSplit = true;
                    }
                }
            }
            if (didSplit) nodes.AddRange(newNodes);
        }

        // traverse the tree to carve rooms and corridors into the grid
        CarveTree(rootNode, grid);

        return grid;
    }

    private void CarveTree(BSPNode node, int[,] grid) {
        if (node.leftChild != null || node.rightChild != null) {
            // traverse down to the leaves
            if (node.leftChild != null) CarveTree(node.leftChild, grid);
            if (node.rightChild != null) CarveTree(node.rightChild, grid);

            // once children are carved, connect them with a corridor
            if (node.leftChild != null && node.rightChild != null) {
                CreateCorridor(node.leftChild, node.rightChild, grid);
            }
        } else {
            // We are at a leaf node, carve the actual room

            // 1. Pick a random starting point, leaving at least a 1-tile wall padding
            int startX = node.bounds.x + Random.Range(1, node.bounds.width - minRoomSize);
            int startY = node.bounds.y + Random.Range(1, node.bounds.height - minRoomSize);

            // 2. Constrain the maximum possible width/height to whatever space is left inside the bounds!
            int roomWidth = Random.Range(minRoomSize, node.bounds.width - (startX - node.bounds.x));
            int roomHeight = Random.Range(minRoomSize, node.bounds.height - (startY - node.bounds.y));

            node.room = new RectInt(startX, startY, roomWidth, roomHeight);

            // Stamp the room onto the grid
            for (int x = node.room.x; x < node.room.x + node.room.width; x++) {
                for (int y = node.room.y; y < node.room.y + node.room.height; y++) {
                    grid[x, y] = 1; // 1 = Floor
                }
            }
        }
    }

    private void CreateCorridor(BSPNode left, BSPNode right, int[,] grid) {
        Vector2Int leftCenter = GetRoomCenter(left);
        Vector2Int rightCenter = GetRoomCenter(right);

        // draw a simple L-shaped corridor between the two centers
        Vector2Int current = leftCenter;

        // move horizontally
        while (current.x != rightCenter.x) {
            grid[current.x, current.y] = 1;
            current.x += (rightCenter.x > current.x) ? 1 : -1;
        }

        // move vertically
        while (current.y != rightCenter.y) {
            grid[current.x, current.y] = 1;
            current.y += (rightCenter.y > current.y) ? 1 : -1;
        }
    }

    private Vector2Int GetRoomCenter(BSPNode node) {
        // if we hit a leaf node, return the exact center of its physical room
        if (node.leftChild == null && node.rightChild == null) {
            return new Vector2Int(Mathf.RoundToInt(node.room.center.x), Mathf.RoundToInt(node.room.center.y));
        }

        // if it's a parent node, just ask its child for a room center
        if (node.leftChild != null) {
            return GetRoomCenter(node.leftChild);
        }

        return GetRoomCenter(node.rightChild);
    }
}
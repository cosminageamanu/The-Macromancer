using UnityEngine;

public class BSPNode {
    public BSPNode leftChild;
    public BSPNode rightChild;
    public RectInt bounds;
    public RectInt room;   // the playable room inside the bounds

    public BSPNode(RectInt bounds) {
        this.bounds = bounds;
    }

    // recursively slice the space in half
    public bool Split(int minNodeSize) {
        // stop if already split
        if (leftChild != null || rightChild != null) return false;

        // determine direction of the split based on width vs height
        bool splitHorizontally = Random.value > 0.5f;
        if (bounds.width > bounds.height && (float)bounds.width / bounds.height >= 1.25f)
            splitHorizontally = false;
        else if (bounds.height > bounds.width && (float)bounds.height / bounds.width >= 1.25f)
            splitHorizontally = true;

        // maximum height or width of the split
        int max = (splitHorizontally ? bounds.height : bounds.width) - minNodeSize;

        if (max <= minNodeSize) return false; // too small to split

        // generate the split coordinate
        int split = Random.Range(minNodeSize, max);

        // create the two child nodes
        if (splitHorizontally) {
            leftChild = new BSPNode(new RectInt(bounds.x, bounds.y, bounds.width, split));
            rightChild = new BSPNode(new RectInt(bounds.x, bounds.y + split, bounds.width, bounds.height - split));
        } else {
            leftChild = new BSPNode(new RectInt(bounds.x, bounds.y, split, bounds.height));
            rightChild = new BSPNode(new RectInt(bounds.x + split, bounds.y, bounds.width - split, bounds.height));
        }

        return true;
    }
}
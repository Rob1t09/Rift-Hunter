using UnityEngine;

[CreateAssetMenu(fileName = "ArtifactData", menuName = "Rift Hunter/Items/Artifact")]
public class ArtifactData : ItemData
{
    public override ItemType Type => ItemType.Artifact;
}

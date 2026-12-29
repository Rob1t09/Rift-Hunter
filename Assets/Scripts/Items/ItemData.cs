using System.Collections.Generic;
using UnityEngine;

public abstract class ItemData : ScriptableObject
{
    public abstract ItemType Type { get; }
    [SerializeField]
    private string id;
    public string Id => id;
    [SerializeField]
    private string displayName;
    public string DisplayName => displayName;
    [SerializeField]
    private Sprite icon;
    public Sprite Icon => icon;
    [SerializeField]
    private List<StatModifier> modifiers;
    public List<StatModifier> Modifiers => modifiers;
    
}

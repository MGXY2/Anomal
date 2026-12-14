using System;
using UnityEngine;

[Serializable]
public class StageDefinition
{
    [Tooltip("Scene name exactly as listed in Build Settings.")]
    public string sceneName;

    public StageType stageType = StageType.Normal;

    [Min(0)]
    [Tooltip("Ammo cost required to unlock and enter this Extra stage. Used only for Extra stages.")]
    public int requiredAmmo = 0;
}

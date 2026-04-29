using System;
using System.Collections.Generic;
using HarmonyDialogueSystem;
using UnityEngine;

[CreateAssetMenu(fileName = "DayDialogueDatabase", menuName = "Dialogue/Day Dialogue Database")]
public class DayDialogueDatabase : ScriptableObject
{
    [SerializeField] private List<DayDialogueEntry> dayEntries = new List<DayDialogueEntry>();

    public bool TryGetEntry(int day, out DayDialogueEntry entry)
    {
        for (int i = 0; i < dayEntries.Count; i++)
        {
            if (dayEntries[i].day == day)
            {
                entry = dayEntries[i];
                return true;
            }
        }

        entry = null;
        return false;
    }
}

[Serializable]
public class DayDialogueEntry
{
    [Min(1)] public int day = 1;

    [Header("Intro")]
    public FileTypeUsed introFileType = FileTypeUsed.Ink;
    public TextAsset introDialogue;

    [Header("Phone")]
    public FileTypeUsed phoneFileType = FileTypeUsed.Ink;
    public TextAsset phoneDialogue;

    [Header("TV")]
    public FileTypeUsed tvFileType = FileTypeUsed.Ink;
    public TextAsset tvDialogue;
}

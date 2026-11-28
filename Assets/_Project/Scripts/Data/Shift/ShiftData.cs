using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class ShiftTrip
{
    public PassengerCard card;
    public bool isFake;
    public bool isCoatEvent;
    [TextArea] public string coatEventText;
}

[CreateAssetMenu(fileName = "New Shift", menuName = "Namekeeper/Shift Data")]
public class ShiftData : ScriptableObject
{
    public int shiftNumber = 1;
    public string shiftTitle = "Смена 1";
    public float patienceMin = 80f;
    public float patienceMax = 90f;
    public List<ShiftTrip> trips = new List<ShiftTrip>();
}
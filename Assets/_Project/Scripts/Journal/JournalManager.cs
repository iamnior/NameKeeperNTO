using System;
using UnityEngine;

public class JournalManager : MonoBehaviour
{
    public static JournalManager Instance { get; private set; }

    public JournalState State { get; private set; } = new JournalState();
    public bool IsShiftActive { get; private set; }
    public int CurrentShiftNumber { get; private set; } = 1;
    public int CurrentTripNumber { get; private set; } = 1;
    public bool HasUnread { get; private set; }

    public event Action<JournalEntry> OnEntryAdded;
    public event Action<AnnouncementEntry> OnAnnouncementAdded;
    public event Action OnUnreadChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void BeginShift(int shiftNumber)
    {
        CurrentShiftNumber = shiftNumber;
        CurrentTripNumber = 1;
        IsShiftActive = true;
    }

    public void EndShift()
    {
        IsShiftActive = false;
    }

    public void SetTrip(int tripNumber) => CurrentTripNumber = tripNumber;
    public void NextTrip() => CurrentTripNumber++;

    public void AddClue(PassengerCard passenger, ClueData clue)
    {
        if (!IsShiftActive || passenger == null || clue == null) return;
        var entry = new JournalEntry
        {
            passengerName = passenger.passengerName,
            zoneName = clue.zoneName,
            text = clue.thoughtText,
            shiftNumber = CurrentShiftNumber,
            tripNumber = CurrentTripNumber
        };
        State.AddEntry(entry);
        HasUnread = true;
        OnEntryAdded?.Invoke(entry);
        OnUnreadChanged?.Invoke();
    }

    public void AddAnnouncement(string title, string text)
    {
        if (!IsShiftActive) return;
        var entry = new AnnouncementEntry { title = title, text = text, shiftNumber = CurrentShiftNumber, isRead = false };
        State.announcements.Add(entry);
        HasUnread = true;
        OnAnnouncementAdded?.Invoke(entry);
        OnUnreadChanged?.Invoke();
    }

    public void MarkAnnouncementRead(AnnouncementEntry entry)
    {
        if (entry == null) return;
        entry.isRead = true;
        RefreshUnread();
    }

    public void MarkAllViewed()
    {
        HasUnread = false;
        OnUnreadChanged?.Invoke();
    }

    private void RefreshUnread()
    {
        HasUnread = State.HasUnreadAnnouncements();
        OnUnreadChanged?.Invoke();
    }
}
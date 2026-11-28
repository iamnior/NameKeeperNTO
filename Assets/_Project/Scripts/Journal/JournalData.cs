using System;
using System.Collections.Generic;

[Serializable]
public class JournalEntry
{
    public string passengerName;
    public string zoneName;
    public string text;
    public int shiftNumber;
    public int tripNumber;
}

[Serializable]
public class AnnouncementEntry
{
    public string title;
    public string text;
    public int shiftNumber;
    public bool isRead;
}

public class JournalState
{
    public Dictionary<string, List<JournalEntry>> notesByPassenger = new Dictionary<string, List<JournalEntry>>();
    public List<AnnouncementEntry> announcements = new List<AnnouncementEntry>();

    public void AddEntry(JournalEntry entry)
    {
        if (!notesByPassenger.TryGetValue(entry.passengerName, out var list))
        {
            list = new List<JournalEntry>();
            notesByPassenger[entry.passengerName] = list;
        }
        list.Add(entry);
    }

    public Dictionary<int, List<JournalEntry>> GetEntriesGroupedByShift(string passengerName)
    {
        var result = new Dictionary<int, List<JournalEntry>>();
        if (!notesByPassenger.TryGetValue(passengerName, out var list)) return result;
        foreach (var e in list)
        {
            if (!result.TryGetValue(e.shiftNumber, out var shiftList))
            {
                shiftList = new List<JournalEntry>();
                result[e.shiftNumber] = shiftList;
            }
            shiftList.Add(e);
        }
        return result;
    }

    public bool HasUnreadAnnouncements()
    {
        foreach (var a in announcements) if (!a.isRead) return true;
        return false;
    }
}

public static class JournalTutorial
{
    public const string Title = "Как играть";
    public const string Text =
        "Ты — ночной лифтёр. Твоя работа — довозить жильцов и решать, кого везти.\n\n" +
        "1. ОСМОТР: кликай по деталям пассажира — лицо, руки, одежда, вещи, зеркало. Каждая деталь — это мысль, она сразу запишется сюда, в журнал.\n\n" +
        "2. ВОПРОСЫ: некоторые детали открывают новые вопросы. Выбирай реплику из трёх.\n\n" +
        "3. СВЕРКА: сравни то, что нашёл, с досье жильца в этом журнале. Журнал ничего не подсказывает — вывод делаешь ты сам.\n\n" +
        "4. РЕШЕНИЕ: отвезти на его этаж, отвезти на другой этаж или выгнать. Решение нельзя отменить.\n\n" +
        "Время идёт всегда, даже когда журнал открыт. Не задерживайся.";
}
using System;
using UnityEngine;

// Serialized IDs: append new cosmetics, never reorder old values.
public enum _ShopItem { NinjaNeon = 0, NinjaStealth = 1, PlasmaKatana = 2, CrimsonKatana = 3, Shield = 4 }

public static class _PlayerResources
{
    public const int HeartCap = 5, RefillSeconds = 300, StartingGold = 100;
    private const string ProfileKey = "NeonAscent.Economy.v1";
    private const int SkinCount = 4;
    [Serializable]
    private sealed class Profile
    {
        public int gold, hearts, boughtShields, ownedMask;
        public int ninja = -1, sword = -1;
        public long nextHeartUtc;
    }
    private static Profile current;
    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => current = null;

    private static Profile Data
    {
        get
        {
            if (current != null) return current;
            string json = PlayerPrefs.GetString(ProfileKey, "");
            if (!string.IsNullOrEmpty(json)) current = JsonUtility.FromJson<Profile>(json);
            if (current == null)
            {
                current = new Profile { gold = Mathf.Max(0, PlayerPrefs.GetInt("TotalCredits", StartingGold)), hearts = HeartCap };
                Save();
            }
            return current;
        }
    }

    private static void Save()
    {
        PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(current));
        PlayerPrefs.Save();
    }

    // Persist the next deadline, not time spent with Main open. Keep partial progress
    // when spending a second heart, catching up offline, or collecting a Cryo heart.
    private static void Sync(long now)
    {
        var d = Data;
        if (d.hearts >= HeartCap) return;
        if (d.nextHeartUtc == 0 || d.nextHeartUtc > now + RefillSeconds)
        {
            d.nextHeartUtc = now + RefillSeconds;
            Save();
        }
        else if (now >= d.nextHeartUtc)
        {
            int gained = (int)Math.Min(HeartCap - d.hearts, 1 + (now - d.nextHeartUtc) / RefillSeconds);
            d.hearts += gained;
            d.nextHeartUtc = d.hearts == HeartCap ? 0 : d.nextHeartUtc + gained * RefillSeconds;
            Save();
        }
    }

    public static int ReadHearts(out int secondsLeft)
    {
        long now = Now;
        Sync(now);
        secondsLeft = Data.hearts >= HeartCap ? 0 : (int)(Data.nextHeartUtc - now);
        return Data.hearts;
    }

    // Play Mode is a test session. Keep real heart costs and offline refill in builds.
    public static bool CanStartRun => Application.isEditor || ReadHearts(out _) > 0;

    public static bool TryStartRun()
    {
        if (Application.isEditor) return true;
        long now = Now;
        Sync(now);
        if (Data.hearts <= 0) return false;
        if (--Data.hearts == HeartCap - 1) Data.nextHeartUtc = now + RefillSeconds;
        Save();
        return true;
    }

    public static void GrantHeart()
    {
        Sync(Now);
        if (Data.hearts < int.MaxValue) Data.hearts++;
        if (Data.hearts >= HeartCap) Data.nextHeartUtc = 0;
        Save();
    }

    public static int Gold => Data.gold;

    // Test store offer. HeartCap limits passive refill, not purchased/bonus hearts.
    public static void GrantAstronautPack()
    {
        Sync(Now);
        var d = Data;
        d.gold = (int)Math.Min(int.MaxValue, (long)d.gold + 100);
        d.hearts = (int)Math.Min(int.MaxValue, (long)d.hearts + 5);
        if (d.hearts >= HeartCap) d.nextHeartUtc = 0;
        Save();
    }

    public static void AddGold(int amount)
    {
        if (amount <= 0) return;
        Data.gold = (int)Math.Min(int.MaxValue, (long)Data.gold + amount);
        Save();
    }

    public static int Price(_ShopItem item) => item switch
    {
        _ShopItem.NinjaNeon => 1000, _ShopItem.NinjaStealth => 1500,
        _ShopItem.PlasmaKatana => 800, _ShopItem.CrimsonKatana => 1200,
        _ShopItem.Shield => 500, _ => -1
    };
    public static string ItemName(_ShopItem item) => item switch
    {
        _ShopItem.NinjaNeon => "Ninja Neon", _ShopItem.NinjaStealth => "Ninja Stealth",
        _ShopItem.PlasmaKatana => "Plasma Katana", _ShopItem.CrimsonKatana => "Crimson Katana",
        _ShopItem.Shield => "Energy Shield", _ => ""
    };
    public static bool Owns(_ShopItem item) => (uint)item < SkinCount && (Data.ownedMask & (1 << (int)item)) != 0;
    public static bool TryBuy(_ShopItem item)
    {
        int price = Price(item);
        if (price < 0 || Data.gold < price || Owns(item)) return false;
        if (item == _ShopItem.Shield)
        {
            if (Data.boughtShields == int.MaxValue) return false;
            Data.boughtShields++;
        }
        else Data.ownedMask |= 1 << (int)item;
        Data.gold -= price;
        Save();
        return true;
    }

    public static int StoredShields => Data.boughtShields;
    public static bool TryUseStoredShield()
    {
        if (Data.boughtShields <= 0) return false;
        Data.boughtShields--;
        Save();
        return true;
    }

    public static bool TryGrantNewSkin(out _ShopItem item)
    {
        int count = 0;
        item = default;
        for (int i = 0; i < SkinCount; i++)
            if (!Owns((_ShopItem)i) && UnityEngine.Random.Range(0, ++count) == 0) item = (_ShopItem)i;
        if (count == 0) return false;
        Data.ownedMask |= 1 << (int)item;
        Save();
        return true;
    }

    public static _ShopItem? Equipped(bool weapon)
    {
        int id = weapon ? Data.sword : Data.ninja;
        return id < 0 ? null : (_ShopItem?)id;
    }
    public static bool TryEquip(bool weapon, _ShopItem? item)
    {
        if (item.HasValue && (!Owns(item.Value) || (((int)item.Value >= 2) != weapon))) return false;
        if (weapon) Data.sword = (int?)item ?? -1;
        else Data.ninja = (int?)item ?? -1;
        Save();
        return true;
    }
}

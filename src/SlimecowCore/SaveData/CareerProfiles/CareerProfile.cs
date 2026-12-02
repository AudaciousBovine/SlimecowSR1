using System;
using Newtonsoft.Json.Linq;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-01: new (Mistress, Career profiles v1: docs/design.md → "Core v1 scope" → Career profiles). One
    // Career profile: the persistent data saves are stored under. v1 holds only the profile itself; features (debt,
    // perks, journal, …) are added as we go.
    // - The id is generated once and never changes (names can repeat and be renamed).
    // - The profile name is free; it defaults to "First Last" (Mistress), or just the first name (the last name is
    //   optional).
    // - The Earth contact (default "Casey") belongs to the profile and can be renamed (design: profile creation).
    // - Icon: a sprite name; empty = the placeholder icon (Mistress: placeholders until the art exists).
    // Missing fields read as defaults, unknown ones are ignored (older / newer files keep loading).
    // [SOURCE] General practice (stable ids, display names separate); our ColorPresetLibrary file handling.
    // [PERFORMANCE] Plain data; JSON only when the profiles file is read or written.

    /// <summary>A Career profile. Changes go through <see cref="CareerLibrary"/> (it saves and raises Changed).</summary>
    public sealed class CareerProfile
    {
        /// <summary>The default Earth contact's name (the game's Casey).</summary>
        public const string DefaultContact = "Casey";

        private const string KeyId = "id", KeyName = "name", KeyFirstName = "firstName", KeyLastName = "lastName",
            KeyContact = "contact", KeyIcon = "icon", KeyCreated = "created";

        /// <summary>Fixed id (never shown, never changes).</summary>
        public string Id { get; }
        /// <summary>The profile's display name (free; defaults to <see cref="DefaultName"/>).</summary>
        public string Name { get; internal set; }
        /// <summary>The rancher's first name (required).</summary>
        public string FirstName { get; internal set; }
        /// <summary>The rancher's last name (optional; empty = none).</summary>
        public string LastName { get; internal set; }
        /// <summary>The Earth contact's name.</summary>
        public string Contact { get; internal set; }
        /// <summary>The icon's sprite name; empty = the placeholder.</summary>
        public string Icon { get; internal set; }
        /// <summary>When the profile was created (null = unknown, e.g. the built-in Beatrix).</summary>
        public DateTimeOffset? Created { get; }
        /// <summary>True for the built-in Beatrix profile (the vanilla profile: never renamed or deleted).</summary>
        public bool BuiltIn { get; }

        internal CareerProfile(string id, string name, string firstName, string lastName, string contact, string icon,
                               DateTimeOffset? created, bool builtIn)
        {
            Id = id;
            FirstName = firstName ?? "";
            LastName = lastName ?? "";
            Name = string.IsNullOrEmpty(name) ? DefaultName(FirstName, LastName) : name;
            Contact = string.IsNullOrEmpty(contact) ? DefaultContact : contact;
            Icon = icon ?? "";
            Created = created;
            BuiltIn = builtIn;
        }

        /// <summary>"First Last", or just the first name when there's no last name. Trimmed; never null.</summary>
        public static string DefaultName(string firstName, string lastName)
        {
            string first = firstName?.Trim() ?? "", last = lastName?.Trim() ?? "";
            return last.Length == 0 ? first : first.Length == 0 ? last : first + " " + last;
        }

        internal JObject ToJson() => new JObject
        {
            [KeyId] = Id,
            [KeyName] = Name,
            [KeyFirstName] = FirstName,
            [KeyLastName] = LastName,
            [KeyContact] = Contact,
            [KeyIcon] = Icon,
            [KeyCreated] = Created?.ToString("o"),
        };

        /// <summary>A profile from its JSON, or null when it has no id or first name (the caller logs).</summary>
        internal static CareerProfile FromJson(JObject json)
        {
            string id = Text(json, KeyId), first = Text(json, KeyFirstName);
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(first)) return null;
            return new CareerProfile(id, Text(json, KeyName), first, Text(json, KeyLastName), Text(json, KeyContact),
                                     Text(json, KeyIcon), Date(json[KeyCreated]), false);
        }

        private static string Text(JObject json, string key)
        {
            var token = json[key];
            return token != null && token.Type == JTokenType.String ? ((string)token).Trim() : null;
        }

        private static DateTimeOffset? Date(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null) return null;
            if (token.Type == JTokenType.Date) return token.ToObject<DateTimeOffset>();
            return DateTimeOffset.TryParse((string)token, out var date) ? date : (DateTimeOffset?)null;
        }
    }
}

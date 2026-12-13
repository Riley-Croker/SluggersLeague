using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Data.Seed;

/// <summary>
/// Rows every installation needs: seasons, owners, stadiums, characters. Written with
/// HasData, so they become INSERTs inside the migrations. Ids are fixed on purpose:
/// EF compares them between migrations, so never renumber a row. To add one, append it
/// with the next id and create a new migration.
/// </summary>
public static class ReferenceData
{
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Season>().HasData(
            new Season { Id = 1, Number = 1, Status = SeasonStatus.Complete, InningsPerGame = 7 },
            new Season { Id = 2, Number = 2, Status = SeasonStatus.Complete, InningsPerGame = 7 },
            new Season { Id = 3, Number = 3, Status = SeasonStatus.Drafting, InningsPerGame = 7 });

        // Everyone who has owned a team. Season 1: Bear, Beau, Brett, Griffin, Isaiah,
        // Masyn, Riley, Ryan. Season 2: Bear, Beau, Brett, Caleb, Jack, Riley.
        string[] owners = ["Bear", "Beau", "Brett", "Caleb", "Griffin", "Isaiah", "Jack", "Masyn", "Riley", "Ryan"];
        modelBuilder.Entity<Owner>().HasData(
            owners.Select((name, i) => new Owner { Id = i + 1, Name = name }));

        // The six stadiums the league has used as home fields.
        string[] fields = ["Mario Stadium", "Peach Ice Garden", "Daisy Cruiser", "Yoshi Park", "Wario City", "DK Jungle"];
        modelBuilder.Entity<Field>().HasData(
            fields.Select((name, i) => new Field { Id = i + 1, Name = name }));

        // Canonical names and speed ratings from the season 2 sheet's speed table, plus
        // characters that appear in games/rosters but weren't in that table (speed null).
        // Sonic-mod characters (Sonic, Shadow, Knuckles …) are left out until the
        // minor-league / custom-character work; they'll be added with IsCustom = true.
        //
        // Naming rule: a character's default color goes by the plain name, and the other
        // colors are separate characters with their own stats (Yoshi is the green one;
        // Blue Yoshi is a variant). So Noki is the blue one, Shy Guy the red one, Toad the
        // red one. The sheet sometimes adds the color ("Blue Noki", "Red Shy Guy",
        // "Red Toad"); the importer maps those through character_aliases.
        (int Id, string Name, int? Speed)[] characters =
        [
            (1, "Baby Daisy", 60), (2, "Baby DK", 40), (3, "Baby Luigi", 80), (4, "Baby Mario", 80),
            (5, "Baby Peach", 60), (6, "Birdo", 50), (7, "Black Mii", null), (8, "Black Yoshi", null),
            (9, "Blooper", 50), (10, "Blue Dry Bones", 50), (11, "Blue Kritter", 35), (12, "Blue Magikoopa", 20),
            (13, "Blue Mii", 60), (14, "Noki", 70), (15, "Blue Pianta", 20), (16, "Blue Shy Guy", 45),
            (17, "Blue Toad", 70), (18, "Blue Yoshi", 80), (19, "Boo", 44), (20, "Boomerang Bro", 30),
            (21, "Bowser", 29), (22, "Bowser Jr.", 70), (23, "Brown Kritter", 40), (24, "Brown Mii", null),
            (25, "Daisy", 50), (26, "Dark Bones", 50), (27, "Diddy Kong", 65), (28, "Dixie Kong", 72),
            (29, "Donkey Kong", 20), (30, "Dry Bones", 50), (31, "Fire Bro", 30), (32, "Funky Kong", 30),
            (33, "Goomba", 40), (34, "Green Dry Bones", 57), (35, "Green Koopa", 64), (36, "Green Magikoopa", 25),
            (37, "Green Mii", 60), (38, "Green Noki", 70), (39, "Green Parakoopa", 52), (40, "Green Shy Guy", 55),
            (41, "Green Toad", 70), (42, "Grey Shy Guy", 45), (43, "Hammer Bro", 30), (44, "King Boo", 40),
            (45, "King K. Rool", 10), (46, "Kritter", 35), (47, "Light Blue Mii", null), (48, "Light Blue Yoshi", 80),
            (49, "Light Green Mii", null), (50, "Luigi", 70), (51, "Mario", 70), (52, "Monty Mole", 70),
            (53, "Orange Mii", null), (54, "Paragoomba", 50), (55, "Peach", 50), (56, "Petey Piranha", 20),
            (57, "Pink Mii", null), (58, "Pink Yoshi", 85), (59, "Purple Mii", 60), (60, "Purple Toad", 70),
            (61, "Red Koopa", 64), (62, "Red Kritter", 35), (63, "Red Magikoopa", 14), (64, "Red Mii", null),
            (65, "Red Noki", 70), (66, "Red Parakoopa", 52), (67, "Red Pianta", 20), (68, "Toad", 70),
            (69, "Red Yoshi", 80), (70, "Shy Guy", 45), (71, "Tiny Kong", 55), (72, "Toadette", 80),
            (73, "Toadsworth", 35), (74, "Waluigi", 50), (75, "Wario", 40), (76, "White Mii", null),
            (77, "White Yoshi", null), (78, "Wiggler", 75), (79, "Yellow Magikoopa", 20), (80, "Yellow Mii", 60),
            (81, "Yellow Pianta", 25), (82, "Yellow Shy Guy", 55), (83, "Yellow Toad", 70), (84, "Yellow Yoshi", 75),
            (85, "Yoshi", 90),
        ];
        modelBuilder.Entity<Character>().HasData(
            characters.Select(c => new Character { Id = c.Id, Name = c.Name, Speed = c.Speed }));

        // Other spellings found in the season 1–2 sheet. Matching is case-insensitive
        // (the column's collation), so "Light Blue mii" needs no alias.
        (int Id, int CharacterId, string Alias)[] aliases =
        [
            (1, 22, "Bowser Junior"), (2, 22, "Bowser Jr"),
            (3, 29, "DK"),
            (4, 56, "Petey Pirhana"),
            (5, 14, "Blue Noki"),     // default-color rule: Noki is the blue one
            (6, 70, "Red Shy Guy"),   // … Shy Guy the red one
            (7, 68, "Red Toad"),      // … Toad the red one
        ];
        modelBuilder.Entity<CharacterAlias>().HasData(
            aliases.Select(a => new CharacterAlias { Id = a.Id, CharacterId = a.CharacterId, Alias = a.Alias }));
    }
}

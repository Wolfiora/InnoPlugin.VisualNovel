namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Provides the starter script used by new story assets and by the plugin tests.
/// </summary>
public static class NarrativeSampleStory
{
    /// <summary>
    /// A short branching story: two menus change an affection score that selects one of two endings.
    /// </summary>
    public const string SOURCE = """
        # After School - a short branching story.
        character Makoto "Makoto" color #ff80a0
        $ affection = 0

        scene school_gate_spring_day with crossfade duration 1
        play music bgm/after_school.mp3 volume 70% loop fadein 1
        "The last bell rang, and someone called out to me at the school gate."
        show Makoto smile
        Makoto "Senpai! You are coming to the club today, right?"
        menu "Go to the club room?":
            "Of course I will" default:
                show Makoto shy
                Makoto "Great... then I will go and make some tea!"
                $ affection += 2
            "I want to go home early today":
                show Makoto surprised
                Makoto "Eh? W-well, all right..."
                $ affection -= 1

        scene club_room_dusk with crossfade duration 1.5
        "In the club room at dusk, only the two of us were left."
        show Makoto calm
        Makoto "Senpai, do you think this game project... can be finished?"
        menu "How do you answer?":
            "It can. We will do it together":
                $ affection += 2
                Makoto "[color=#ff4060]Yes![/color] I believe in you, senpai."
            "Honestly, it will be hard":
                $ affection += 1
                Makoto "...True. But I still want to try."

        "(Current affection: {affection})"
        if affection >= 3:
            call good_ending
        else:
            call normal_ending
        hide Makoto
        stop music fadeout 1

        label good_ending:
            show Makoto shy
            Makoto "Um... let us come to the club room together tomorrow too. It is a promise!"
            "-- Good Ending reached."

        label normal_ending:
            show Makoto eyes_closed
            Makoto "Mm... get some rest too, senpai."
            "-- Normal Ending reached."
        """;
}

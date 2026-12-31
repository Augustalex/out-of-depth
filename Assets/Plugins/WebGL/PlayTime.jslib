// The setting and the start of a match, for https://www.522.games/play.js on the page around the game.
mergeInto(LibraryManager.library, {
  PlayTimeOn: function () {
    try {
      return localStorage.getItem("522-play-time") === "off" ? 0 : 1;
    } catch (e) {
      // Nobody could turn it off then, so play.js does not count
      return 0;
    }
  },
  PlayTimeTurn: function (on) {
    try {
      if (on) localStorage.removeItem("522-play-time");
      else localStorage.setItem("522-play-time", "off");
    } catch (e) {}
  },
  PlayTimePlaying: function (playing) {
    window.playing522 = !!playing;
  },
});

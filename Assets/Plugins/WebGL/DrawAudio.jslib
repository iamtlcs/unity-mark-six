mergeInto(LibraryManager.library, {
  WebLanguage: function(choice) { return window.markSixLanguage(choice); },
  DrawMusic: function(state, level) {
    if (window.markSixAudio) window.markSixAudio(state, level);
  }
});

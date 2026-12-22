mergeInto(LibraryManager.library, {
  DrawMusic: function(state, level) {
    if (window.markSixAudio) window.markSixAudio(state, level);
  }
});

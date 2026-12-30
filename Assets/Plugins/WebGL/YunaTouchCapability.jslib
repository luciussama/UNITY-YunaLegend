mergeInto(LibraryManager.library, {
    YunaTouchCapacity: function () {
        return navigator.maxTouchPoints > 0 ? 1 : 0;
    }
});

// Character counter for the description fields
$(function () {
    $("textarea[data-counter]").on("input", function () {
        $($(this).data("counter")).text($(this).val().length + " / 400 characters");
    }).trigger("input");
});

// LostLink - custom jQuery behaviour
$(function () {

    // Live match preview on Report Found: AJAX after a pause in typing --------
    var $previewForm = $("form[data-preview-url]");
    var previewTimer = null;
    $previewForm.on("input change", "input, select, textarea", function () {
        clearTimeout(previewTimer);
        previewTimer = setTimeout(loadPreview, 350);
    });

    function loadPreview() {
        // Only the fields used for matching. The secret answer is never sent here.
        var fields = {
            category: $("#Category").val(), colour: $("#Colour").val(), brand: $("#Brand").val(),
            location: $("#Location").val(), dateFound: $("#DateFound").val(), description: $("#Description").val()
        };

        $.getJSON($previewForm.data("preview-url"), fields)
            .done(function (matches) {
                var $box = $("#matchPreview").hide().empty();
                if (matches.length === 0) {
                    $box.append("<div class='alert alert-info mb-0 small'>" +
                        "No lost report matches yet.</div>");
                } else {
                    $.each(matches, function (i, m) {
                        var tone = m.level === "High" ? "success" : "warning";
                        var $card = $("<div>").addClass("card mb-2 border-" + tone);
                        var $body = $("<div>").addClass("card-body py-2").appendTo($card);
                        $("<strong>").text(m.score + "/100 · " + m.level + " potential").appendTo($body);
                        $("<br>").appendTo($body);
                        $("<span>").addClass("small").text(m.lostSummary).appendTo($body);
                        var $reasons = $("<ul>").addClass("small mb-0 mt-1").appendTo($body);
                        $.each(m.reasons, function (_, reason) {
                            $("<li>").text(reason).appendTo($reasons);
                        });
                        $box.append($card);
                    });
                }
                $box.fadeIn("fast");
            })
            .fail(function () {
                $("#matchPreview").html(
                    "<div class='text-muted small'>Preview unavailable.</div>");
            });
    }

    // Character counter for the description fields -----------------------
    $("textarea[data-counter]").on("input", function () {
        var len = $(this).val().length;
        $($(this).data("counter")).text(len + " / 400 characters");
    }).trigger("input");    // show the current length on page load too

    // Match Centre: click a row to expand the scoring reasons ------------
    $("tr[data-reasons]").on("click", function () {
        $(this).next("tr.reasons").toggle();
    });

    // Home page: animate the statistic counters ---------------------------
    $(".stat-count").each(function () {
        var $el = $(this);
        var target = parseInt($el.data("count"), 10) || 0;
        $({ n: 0 }).animate({ n: target }, {
            duration: 900,
            easing: "swing",
            step: function (now) { $el.text(Math.round(now)); },
            complete: function () { $el.text(target); }
        });
    });
});

/* ============================================================
   Bullows PaintBooth Pro — proposal.js
   Proposal Create page — autocomplete + PDF + price calc
   ============================================================ */

/* ════════════════════════════════════════════════════════
   1. AUTOCOMPLETE
════════════════════════════════════════════════════════ */
function initAutocomplete(searchUrl) {
    $('#txtSalesNO').on('input', function () {
        var term = $.trim($(this).val());
        if (term.length < 1) { $('#propDropdown').hide().empty(); return; }

        $.post(searchUrl, { enquiryCode: term }, function (data) {
            var $dd = $('#propDropdown').empty();
            if (data.success && data.results.length > 0) {
                $.each(data.results, function (i, code) {
                    $('<div class="prop-dropdown-item">').text(code).appendTo($dd);
                });
                $dd.show();
            } else { $dd.hide(); }
        });
    });

    $(document).on('click', '.prop-dropdown-item', function () {
        $('#txtSalesNO').val($(this).text());
        $('#propDropdown').hide().empty();
    });

    $(document).on('click', function (e) {
        if (!$(e.target).closest('#txtSalesNO, #propDropdown').length)
            $('#propDropdown').hide();
    });

    $('#txtSalesNO').on('keydown', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); $('#btnSearch').trigger('click'); }
    });
}


/* ════════════════════════════════════════════════════════
   2. SEARCH — POST to ShowProposalForm, redirect with SalesNO
════════════════════════════════════════════════════════ */
function initSearch(showUrl) {
    $('#btnSearch').on('click', function () {
        var code = $.trim($('#txtSalesNO').val());
        if (!code) { PB.toast('Please enter an enquiry code.', 'warning'); return; }

        var $btn = $(this);
        $btn.prop('disabled', true)
            .html('<i class="bi bi-hourglass-split"></i> Loading...');

        var $form = $('<form method="post" style="display:none">')
            .attr('action', showUrl)
            .append($('<input type="hidden" name="SalesNO">').val(code))
            .append($('<input type="hidden" name="__RequestVerificationToken">')
                .val($('input[name="__RequestVerificationToken"]').val()));

        $('body').append($form);
        $form.submit();
    });
}


/* ════════════════════════════════════════════════════════
   3. PRICE CALCULATIONS  (Total, Discount, GST, Gross)
════════════════════════════════════════════════════════ */
function initPriceCalc() {

    function recalc() {
        var total = 0;
        $('.price-input').each(function () {
            total += parseFloat($(this).val()) || 0;
        });
        $('#totalPrice').val(total.toFixed(0));

        var discPct = parseFloat($('#discountPercentage').val()) || 0;
        var discAmt = (total * discPct) / 100;
        $('#discountAmount').val(discAmt.toFixed(0));

        var finalPrice = total - discAmt;
        $('#finalPrice').val(finalPrice.toFixed(0));

        var gstPct = parseFloat($('#gstPercentage').val()) || 0;
        var gstAmt = (finalPrice * gstPct) / 100;
        $('#gstAmount').val(gstAmt.toFixed(0));

        $('#grossAmount').val((finalPrice + gstAmt).toFixed(0));
    }

    $(document).on('input', '.price-input, #discountPercentage, #gstPercentage', recalc);
    recalc(); // run on page load for edit mode
}


/* ════════════════════════════════════════════════════════
   4. PDF DOWNLOAD
   Each page group is rendered separately and starts on a
   fresh page (pdf.addPage), so sections never begin at the
   bottom of a page and no blank gaps are left.
   Group rules:
     - page 1      = company header + first section (letter)
     - every other .prop-section starts a new page
     - a .prop-no-break section stays with the section before it
       (Scope of Supply → Basis of Design, Make List → Utilities)
════════════════════════════════════════════════════════ */

// Wrap the live sections into page groups (real elements are moved, so typed prices/radios are kept)
function wrapPdfPages(root) {
    var pages = [], cur = null;
    Array.prototype.slice.call(root.children).forEach(function (el) {
        var startsPage = !cur ||
            (el.classList.contains('prop-section') &&
                !el.classList.contains('prop-section-first') &&
                !el.classList.contains('prop-no-break'));
        if (startsPage) {
            cur = document.createElement('div');
            cur.className = 'prop-page';
            root.insertBefore(cur, el);
            pages.push(cur);
        }
        cur.appendChild(el);
    });
    return pages;
}

// Put everything back exactly as it was
function unwrapPdfPages(pages) {
    pages.forEach(function (pg) {
        if (!pg.parentNode) return;
        while (pg.firstChild) pg.parentNode.insertBefore(pg.firstChild, pg);
        pg.parentNode.removeChild(pg);
    });
}

function loadPdfImage(src, cb) {
    var img = new Image();
    img.crossOrigin = 'anonymous';
    img.onload = function () { cb(img); };
    img.onerror = function () { cb(null); };
    img.src = src;
}

// Header band (pages 2+) and footer (all pages)
function decoratePdfPages(pdf, logo, fileNo, revLabel, currentDate) {
    var total = pdf.internal.getNumberOfPages();
    var pageW = pdf.internal.pageSize.getWidth();
    var pageH = pdf.internal.pageSize.getHeight();

    for (var i = 1; i <= total; i++) {
        pdf.setPage(i);

        // page 1 already has the company header in the content
        if (i > 1) {
            pdf.setFillColor(255, 255, 255);
            pdf.rect(0, 0, pageW, 28, 'F');

            if (logo) {
                try { pdf.addImage(logo, 'PNG', 10, 3, 18, 10); } catch (e) { /* skip logo */ }
            }

            pdf.setFont('helvetica', 'bold');
            pdf.setFontSize(10);
            pdf.setTextColor(231, 60, 37);
            pdf.text('Bullows Paint Equipment Private Limited', 31, 9);

            pdf.setFont('helvetica', 'normal');
            pdf.setFontSize(7.5);
            pdf.setTextColor(80, 80, 80);
            pdf.text('BP/AVG/' + fileNo + '/' + revLabel, 10, 17);
            pdf.text(currentDate || '', pageW - 10, 22, { align: 'right' });

            pdf.setDrawColor(220, 220, 220);
            pdf.setLineWidth(0.3);
            pdf.line(10, 26, pageW - 10, 26);
        }

        // footer — all pages
        pdf.setFont('helvetica', 'normal');
        pdf.setFontSize(8);
        pdf.setTextColor(160, 160, 160);
        pdf.text('Page ' + i + ' of ' + total, pageW / 2, pageH - 6, { align: 'center' });

        pdf.setFontSize(7);
        pdf.text('Bullows Paint Equipment Pvt. Ltd.', 10, pageH - 6);
    }
}

function initPDF(salesNo, revisionNo, currentDate) {
    $('#btnDownloadPDF').on('click', function () {
        if (document.activeElement) document.activeElement.blur();   // commit any contenteditable edit

        var $btn = $(this);
        $btn.prop('disabled', true)
            .html('<i class="bi bi-hourglass-split"></i> Generating PDF...');

        var root = document.getElementById('proposalContent');
        var fileNo = salesNo || $.trim($('#txtSalesNO').val()) || 'Proposal';
        var revLabel = 'R' + (revisionNo || '0');

        var pages = wrapPdfPages(root);

        var options = {
            filename: 'Proposal_' + fileNo + '.pdf',
            margin: [30, 10, 18, 10],                 // top 30 clears the drawn header band
            html2canvas: {
                scale: 2,
                useCORS: true,
                logging: false,
                letterRendering: true,
                windowWidth: 794,
                scrollX: 0,
                scrollY: 0,
                backgroundColor: '#ffffff',
                onclone: function (clonedDoc) {
                    // light theme only in the clone — the screen stays as it is
                    var r = clonedDoc.documentElement;
                    r.setAttribute('data-theme', 'light');
                    r.setAttribute('data-bs-theme', 'light');
                    r.classList.remove('dark', 'dark-mode', 'theme-dark');
                    clonedDoc.body.classList.remove('dark', 'dark-mode', 'theme-dark');

                    // html2pdf renders a copy of each .prop-page → mark it for the white PDF styles
                    clonedDoc.querySelectorAll('.prop-page').forEach(function (el) {
                        el.classList.add('pdf-export');
                    });
                }
            },
            jsPDF: { unit: 'mm', format: 'a4', orientation: 'portrait', compress: true },
            pagebreak: {
                mode: ['css', 'legacy'],
                // only rows / small blocks are protected; sections are split into pages by addPage()
                avoid: ['tr', '.pb-keep', '.prop-no-break', '.prop-signature', '.prop-cc-block',
                    '.prop-payment-table', '.prop-price-total-row', '.prop-doc-footer']
            }
        };

        function finish() {
            unwrapPdfPages(pages);
            $btn.prop('disabled', false)
                .html('<i class="bi bi-file-pdf"></i> Download PDF');
        }

        loadPdfImage('/img/logo.png', function (logo) {
            try {
                // first group creates the PDF …
                var worker = html2pdf().set(options).from(pages[0]).toPdf();

                // … every next group starts on a fresh page
                pages.slice(1).forEach(function (pg) {
                    worker = worker
                        .get('pdf').then(function (pdf) { pdf.addPage(); })
                        .from(pg).toContainer().toCanvas().toPdf();
                });

                worker
                    .get('pdf').then(function (pdf) {
                        decoratePdfPages(pdf, logo, fileNo, revLabel, currentDate);
                    })
                    .save()
                    .then(finish)
                    .catch(function (err) {
                        console.error('PDF error:', err);
                        if (window.PB && PB.toast) PB.toast('PDF generation failed.', 'error');
                        finish();
                    });
            } catch (err) {
                console.error('PDF error:', err);
                if (window.PB && PB.toast) PB.toast('PDF generation failed.', 'error');
                finish();
            }
        });
    });
}


/* ════════════════════════════════════════════════════════
   5. WORD DOWNLOAD — editable .docx built from the proposal
      exactly as it is on screen (same content as the PDF):
      - typed prices / selected radios become plain text
      - unticked Basis of Design, Scope of Supply and
        contents rows are left out
      - images are embedded, each page group starts on a
        new page (same grouping as the PDF)
   Needs html-docx-js + FileSaver (loaded in the view).
════════════════════════════════════════════════════════ */
var WORD_CSS =
    'body{font-family:Calibri,Arial,sans-serif;font-size:10.5pt;color:#12151f;}' +
    'p{margin:3pt 0;}' +
    'table{border-collapse:collapse;width:100%;margin-bottom:8pt;}' +
    'td,th{border:1px solid #b8bdcc;padding:4pt 6pt;vertical-align:middle;font-size:10pt;text-align:left;}' +
    'thead th{background:#f0f2f8;font-weight:bold;}' +
    'td table,td table td{border:none;}' +
    'td table td{padding:0 3pt;}' +
    '.hdr td{border:none;padding:2pt;}' +
    '.prop-company-name{color:#e73c25;font-size:15pt;font-weight:bold;}' +
    '.prop-company-address{font-size:8.5pt;}' +
    '.prop-ref-line{font-weight:bold;}' +
    '.prop-cc-block{border:1px solid #b8bdcc;padding:4pt;font-size:9pt;}' +
    '.prop-payment-table td{border:none;}' +
    '.prop-price-total-row td{font-weight:bold;}';

// Image → embedded PNG (data URL) with a fixed size Word understands
function imageToDataUrl(src, maxW) {
    return new Promise(function (resolve) {
        var im = new Image();
        im.crossOrigin = 'anonymous';
        im.onload = function () {
            try {
                var w = im.naturalWidth || 150, h = im.naturalHeight || 150;
                var c = document.createElement('canvas');
                c.width = w; c.height = h;
                c.getContext('2d').drawImage(im, 0, 0, w, h);
                var outW = Math.min(w, maxW || 220);
                resolve({ url: c.toDataURL('image/png'), w: outW, h: Math.round(h * outW / w) });
            } catch (e) { resolve(null); }          // cross-origin image without CORS → skipped
        };
        im.onerror = function () { resolve(null); };
        im.src = src;
    });
}

// Keep only the inline styles Word handles well (drops var(--…) theme colours)
function cleanWordStyle(el) {
    var s = el.style, keep = [];
    if (s.textAlign) keep.push('text-align:' + s.textAlign);
    if (s.width && s.width.indexOf('var(') < 0) keep.push('width:' + s.width);
    if (s.fontWeight) keep.push('font-weight:' + s.fontWeight);
    if (s.verticalAlign) keep.push('vertical-align:' + s.verticalAlign);
    if (s.fontSize && s.fontSize.indexOf('var(') < 0) keep.push('font-size:' + s.fontSize);
    if (keep.length) el.setAttribute('style', keep.join(';'));
    else el.removeAttribute('style');
}

function buildWordHtml(root) {
    var clone = root.cloneNode(true);
    var srcAll = root.querySelectorAll('*');
    var dstAll = clone.querySelectorAll('*');
    var drop = [], imgJobs = [];

    // ── 1. walk original + copy in parallel (same order) ──
    for (var i = 0; i < srcAll.length; i++) {
        var s = srcAll[i], d = dstAll[i];
        if (!d) continue;

        // anything hidden on screen (e.g. rotating-table text when "No") is left out
        if (window.getComputedStyle(s).display === 'none') { drop.push(d); continue; }

        if (s.tagName === 'INPUT') {
            var type = (s.type || 'text').toLowerCase();

            if (type === 'checkbox') {
                if (!s.checked) {
                    var row = d.closest('#tblBasisOfDesign tr, #tblScopeOfSupply tr, .prop-edit-list tr, .prop-checklist li');
                    if (row) drop.push(row);
                }
                drop.push(d);
            } else if (type === 'radio') {
                var lbl = d.closest('label');
                if (!s.checked) drop.push(lbl || d);   // keep only the selected option's text
                else drop.push(d);
            } else {
                var span = document.createElement('span');
                span.textContent = s.value || '';
                d.parentNode.replaceChild(span, d);    // typed / calculated value as plain text
            }
            continue;
        }

        if (s.tagName === 'IMG') imgJobs.push({ src: s, dst: d });
    }

    drop.forEach(function (el) { if (el && el.parentNode) el.parentNode.removeChild(el); });

    // ── 2. screen-only controls ──
    clone.querySelectorAll('.bod-chk-col, .bod-del-col, .bod-actions, button')
        .forEach(function (el) { el.parentNode && el.parentNode.removeChild(el); });
    clone.querySelectorAll('[contenteditable]').forEach(function (el) { el.removeAttribute('contenteditable'); });

    // ── 3. contents list → plain paragraphs (avoids double numbering in Word) ──
    clone.querySelectorAll('.prop-checklist').forEach(function (ol) {
        var div = document.createElement('div');
        ol.querySelectorAll('li').forEach(function (li) {
            var p = document.createElement('p');
            p.textContent = '☑  ' + li.textContent.replace(/\s+/g, ' ').trim();
            div.appendChild(p);
        });
        ol.parentNode.replaceChild(div, ol);
    });

    // ── 4. company header → table (Word ignores flex layout) ──
    var hdr = clone.querySelector('.prop-company-header');
    if (hdr) {
        var cols = root.querySelectorAll('.prop-company-header .prop-company-address > div');
        var refs = root.querySelectorAll('.prop-company-header .prop-ref-line span');
        var logo = hdr.querySelector('img');
        var t = document.createElement('div');
        t.innerHTML =
            '<table class="hdr" style="width:100%"><tr>' +
            '<td style="width:70px" class="logo-cell"></td>' +
            '<td><span class="prop-company-name">Bullows Paint Equipment Private Limited</span><br/>' +
            '<span class="prop-company-address">' + (cols[0] ? cols[0].innerHTML : '') + '</span></td>' +
            '<td style="text-align:right" class="prop-company-address">' + (cols[1] ? cols[1].innerHTML : '') + '</td>' +
            '</tr></table>' +
            '<table class="hdr" style="width:100%"><tr>' +
            '<td class="prop-ref-line">' + (refs[0] ? refs[0].textContent : '') + '</td>' +
            '<td class="prop-ref-line" style="text-align:right">' + (refs[1] ? refs[1].textContent : '') + '</td>' +
            '</tr></table>';
        if (logo) t.querySelector('.logo-cell').appendChild(logo);   // keep the same <img> (already in imgJobs)
        hdr.parentNode.replaceChild(t, hdr);
    }

    // ── 5. page breaks — same groups as the PDF ──
    var first = true;
    Array.prototype.slice.call(clone.children).forEach(function (el) {
        var startsPage = el.classList && el.classList.contains('prop-section') &&
            !el.classList.contains('prop-section-first') &&
            !el.classList.contains('prop-no-break');
        if (startsPage && !first) {
            var br = document.createElement('br');
            br.setAttribute('clear', 'all');
            br.setAttribute('style', 'page-break-before:always');
            clone.insertBefore(br, el);
        }
        if (el.classList && el.classList.contains('prop-section')) first = false;
    });

    // ── 6. Word-friendly inline styles ──
    clone.querySelectorAll('[style]').forEach(function (el) {
        if (el.tagName !== 'BR') cleanWordStyle(el);
    });

    // ── 7. embed images ──
    var jobs = imgJobs.map(function (j) {
        if (!j.dst.isConnected && !clone.contains(j.dst)) return Promise.resolve();
        var shownW = j.src.getBoundingClientRect().width;
        var maxW = Math.min(shownW > 0 ? shownW : 220, 500);
        return imageToDataUrl(j.src.currentSrc || j.src.src, maxW).then(function (r) {
            if (!r) { j.dst.parentNode && j.dst.parentNode.removeChild(j.dst); return; }
            j.dst.setAttribute('src', r.url);
            j.dst.setAttribute('width', r.w);
            j.dst.setAttribute('height', r.h);
            j.dst.removeAttribute('style');
        });
    });

    return Promise.all(jobs).then(function () {
        return '<!DOCTYPE html><html><head><meta charset="utf-8"><style>' + WORD_CSS +
            '</style></head><body>' + clone.innerHTML + '</body></html>';
    });
}

function initWord(salesNo) {
    var $btn = $('#btnDownloadWord');
    if (!$btn.length) return;

    $btn.on('click', function () {
        if (typeof htmlDocx === 'undefined' || typeof saveAs === 'undefined') {
            PB.toast('Word library is still loading. Please try again in a moment.', 'warning');
            return;
        }
        if (document.activeElement) document.activeElement.blur();   // commit any inline edit

        $btn.prop('disabled', true)
            .html('<i class="bi bi-hourglass-split"></i> Generating Word...');

        function done() {
            $btn.prop('disabled', false)
                .html('<i class="bi bi-file-word"></i> Download Word');
        }

        buildWordHtml(document.getElementById('proposalContent'))
            .then(function (html) {
                var blob = htmlDocx.asBlob(html, {
                    orientation: 'portrait',
                    margins: { top: 720, right: 720, bottom: 720, left: 720, header: 360, footer: 360 }
                });
                saveAs(blob, 'Proposal_' + (salesNo || 'Proposal') + '.docx');
                done();
            })
            .catch(function (err) {
                console.error('Word error:', err);
                PB.toast('Word generation failed.', 'error');
                done();
            });
    });
}


/* ════════════════════════════════════════════════════════
   6. AUTO-DISMISS ALERTS
════════════════════════════════════════════════════════ */
function initAlerts() {
    $('[data-auto-dismiss]').each(function () {
        var $el = $(this);
        setTimeout(function () { $el.fadeOut(400, function () { $el.remove(); }); }, 4000);
    });
}

/* ════════════════════════════════════════════════════════
   6b. EXHAUST DUCTING — editable shed height / above shed
════════════════════════════════════════════════════════ */
function initDuctEdit() {
    function num(sel) { return parseFloat($(sel).text()) || 0; }
    function r2(v) { return Math.round(v * 100) / 100; }

    // Shed height or above shed changed: update length and total
    $(document).on('input', '#shedHeight, #aboveShed', function () {
        $('#ductLength').text(r2(num('#shedHeight')));
        $('#totalDuctHeight').text(r2(num('#shedHeight') + num('#aboveShed')));
    });

    // No Enter key (it would add a new line inside the box)
    $(document).on('keydown', '.duct-edit', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); $(this).blur(); }
    });
}
/* ════════════════════════════════════════════════════════
   7. BASIS OF DESIGN — edit values, include/exclude, add/delete items
════════════════════════════════════════════════════════ */
function initBasisOfDesign(baseUrl) {
    var $tbl = $('#tblBasisOfDesign');
    if (!$tbl.length) return;                       // no proposal loaded yet

    function token() { return $('input[name="__RequestVerificationToken"]').val(); }
    function enquiryId() { return $tbl.data('enquiry-id'); }

    function renumber() {
        var n = 0;
        $tbl.find('tbody tr').each(function () {
            var inc = $(this).find('.bod-chk').is(':checked');
            $(this).toggleClass('bod-excluded', !inc);
            $(this).find('.bod-no').text(inc ? (++n) + '.' : '');
        });
    }

    function save(rowKey, field, value, onFail) {
        $.post(baseUrl + 'SaveBasisOfDesign', {
            enquiryId: enquiryId(), rowKey: rowKey, field: field, value: value,
            __RequestVerificationToken: token()
        }).done(function (res) {
            if (!res.success) { PB.toast(res.message, 'error'); onFail && onFail(); }
        }).fail(function () {
            PB.toast('Save failed', 'error'); onFail && onFail();
        });
    }

    renumber();

    // ── checkbox: include / exclude ──
    $tbl.on('change', '.bod-chk', function () {
        var $chk = $(this);
        var checked = $chk.is(':checked');
        renumber();
        save($chk.closest('tr').data('key'), 'IsIncluded', checked ? 'true' : 'false', function () {
            $chk.prop('checked', !checked); renumber();
        });
    });

    // ── inline edit ──
    $tbl.on('focus', '[contenteditable]', function () {
        $(this).data('orig', $.trim($(this).text()));
    });
    $tbl.on('keydown', '[contenteditable]', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); $(this).blur(); }
    });
    $tbl.on('blur', '[contenteditable]', function () {
        var $cell = $(this);
        var value = $.trim($cell.text());
        $cell.text(value);
        if (value === $cell.data('orig')) return;
        save($cell.closest('tr').data('key'), $cell.data('field'), value, function () {
            $cell.text($cell.data('orig'));
        });
    });

    // ── add item ──
    $('#btnAddBodItem').on('click', function () {
        $.post(baseUrl + 'AddBasisOfDesignItem', {
            enquiryId: enquiryId(),
            __RequestVerificationToken: token()
        }).done(function (res) {
            if (!res.success) { PB.toast(res.message, 'error'); return; }
            var $row = $(
                '<tr data-key="' + res.rowKey + '" class="bod-custom">' +
                '<td class="bod-chk-col"><input type="checkbox" class="bod-chk" checked /></td>' +
                '<td class="bod-no" style="color:var(--text-muted);"></td>' +
                '<td class="bod-desc" contenteditable="true" data-field="Description" data-ph="Description"></td>' +
                '<td class="bod-val" contenteditable="true" data-field="Value" data-ph="Value"></td>' +
                '<td class="bod-del-col"><button type="button" class="bod-del" title="Delete item"><i class="bi bi-trash"></i></button></td>' +
                '</tr>');
            $tbl.find('tbody').append($row);
            renumber();
            $row.find('.bod-desc').focus();
        }).fail(function () { PB.toast('Could not add item', 'error'); });
    });
   

    // ── delete item ──
    $tbl.on('click', '.bod-del', function () {
        var $row = $(this).closest('tr');
        if (!confirm('Delete this item?')) return;
        $.post(baseUrl + 'DeleteBasisOfDesignItem', {
            enquiryId: enquiryId(),
            rowKey: $row.data('key'),
            __RequestVerificationToken: token()
        }).done(function (res) {
            if (!res.success) { PB.toast(res.message, 'error'); return; }
            $row.remove();
            renumber();
        }).fail(function () { PB.toast('Delete failed', 'error'); });
    });
}

/* ════════════════════════════════════════════════════════
   8. EDITABLE LISTS — Make List + Exclusions
      inline edit, add item, delete item (saved per enquiry)
════════════════════════════════════════════════════════ */
/* ════════════════════════════════════════════════════════
   8. EDITABLE LISTS — Make List + Exclusions
      include/exclude (default + custom rows),
      inline edit, add item, delete item (custom rows only)
════════════════════════════════════════════════════════ */
function initEditableLists(baseUrl) {
    var $tables = $('.prop-edit-list');
    if (!$tables.length) return;

    function token() { return $('input[name="__RequestVerificationToken"]').val(); }

    function renumber($tbl) {
        var n = 0;
        $tbl.find('tbody tr').each(function () {
            var $no = $(this).find('.pl-no');
            if (!$no.length) return;                         // heading rows
            var $chk = $(this).find('.pl-chk');
            var inc = !$chk.length || $chk.is(':checked');
            $(this).toggleClass('pl-excluded', !inc);
            $no.text(inc ? (++n) + '.' : '');
        });
    }

    function rowHtml(listType, id) {
        var chk = '<td class="bod-chk-col"><input type="checkbox" class="pl-chk" checked /></td>';
        var del = '<td class="bod-del-col"><button type="button" class="bod-del pl-del" title="Delete item"><i class="bi bi-trash"></i></button></td>';
        if (listType === 'Make') {
            return '<tr data-id="' + id + '" class="pl-custom">' + chk +
                '<td class="pl-no" style="text-align:center; color:var(--text-muted);"></td>' +
                '<td class="pl-cell" contenteditable="true" data-field="Col1" data-ph="Equipment"></td>' +
                '<td class="pl-cell" contenteditable="true" data-field="Col2" data-ph="Make"></td>' +
                del + '</tr>';
        }
        return '<tr data-id="' + id + '" class="pl-custom">' + chk +
            '<td class="pl-no" style="text-align:center;"></td>' +
            '<td class="pl-cell" contenteditable="true" data-field="Col1" data-ph="Description"></td>' +
            del + '</tr>';
    }

    $tables.each(function () { renumber($(this)); });

    // ── checkbox: include / exclude ──
    $tables.on('change', '.pl-chk', function () {
        var $chk = $(this);
        var $row = $chk.closest('tr');
        var $tbl = $row.closest('table');
        var checked = $chk.is(':checked');
        renumber($tbl);

        var req = ($row.data('default') !== undefined)
            ? $.post(baseUrl + 'SetProposalDefaultIncluded', {
                enquiryId: $tbl.data('enquiry-id'),
                listType: $tbl.data('list-type'),
                index: $row.data('default'),
                included: checked,
                __RequestVerificationToken: token()
            })
            : $.post(baseUrl + 'SaveProposalListItem', {
                itemId: $row.data('id'),
                field: 'IsIncluded',
                value: checked ? 'true' : 'false',
                __RequestVerificationToken: token()
            });

        function undo(msg) {
            PB.toast(msg || 'Save failed', 'error');
            $chk.prop('checked', !checked);
            renumber($tbl);
        }
        req.done(function (res) { if (!res.success) undo(res.message); })
            .fail(function (xhr) { undo('Save failed (' + xhr.status + ')'); });
    });

    // ── inline edit → save on blur ──
    $tables.on('focus', '.pl-cell[contenteditable]', function () {
        $(this).data('orig', $.trim($(this).text()));
    });
    $tables.on('keydown', '.pl-cell[contenteditable]', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); $(this).blur(); }
    });
    $tables.on('blur', '.pl-cell[contenteditable]', function () {
        var $cell = $(this);
        var value = $.trim($cell.text());
        $cell.text(value);
        if (value === $cell.data('orig')) return;

        $.post(baseUrl + 'SaveProposalListItem', {
            itemId: $cell.closest('tr').data('id'),
            field: $cell.data('field'),
            value: value,
            __RequestVerificationToken: token()
        }).done(function (res) {
            if (!res.success) { PB.toast(res.message || 'Save failed', 'error'); $cell.text($cell.data('orig')); }
        }).fail(function () {
            PB.toast('Save failed', 'error'); $cell.text($cell.data('orig'));
        });
    });

    // ── add item ──
    $('.pl-add').on('click', function () {
        var $tbl = $($(this).data('target'));
        var listType = $tbl.data('list-type');

        $.post(baseUrl + 'AddProposalListItem', {
            enquiryId: $tbl.data('enquiry-id'),
            listType: listType,
            __RequestVerificationToken: token()
        }).done(function (res) {
            if (!res.success) { PB.toast(res.message || 'Could not add item', 'error'); return; }
            var $row = $(rowHtml(listType, res.itemId));
            $tbl.find('tbody').append($row);
            renumber($tbl);
            $row.find('.pl-cell').first().focus();
        }).fail(function (xhr) {
            console.error('AddProposalListItem failed', xhr.status, xhr.responseText);
            PB.toast('Could not add item (' + xhr.status + ')', 'error');
        });
    });

    // ── delete item (custom rows only) ──
    $tables.on('click', '.pl-del', function () {
        var $row = $(this).closest('tr');
        var $tbl = $row.closest('table');
        if (!confirm('Delete this item?')) return;

        $.post(baseUrl + 'DeleteProposalListItem', {
            itemId: $row.data('id'),
            __RequestVerificationToken: token()
        }).done(function (res) {
            if (!res.success) { PB.toast(res.message || 'Delete failed', 'error'); return; }
            $row.remove();
            renumber($tbl);
        }).fail(function () { PB.toast('Delete failed', 'error'); });
    });
}

/* ============================================================================
 * app.js —— 页面的交互逻辑（把界面上的按钮和“桥”连起来）
 *
 * 依赖：bridge.js 已经加载，window.Bridge 可用。
 * 本文件的写法刻意保持简单：没有框架、没有构建工具，改完存盘按 F5 就能看效果。
 * ========================================================================== */
(function () {
    'use strict';

    // 一个偷懒的简写：$('id') 等于 document.getElementById('id')
    function $(id) {
        return document.getElementById(id);
    }

    /* ------------------------------------------------------------------
     * 通用的提示框
     * ------------------------------------------------------------------ */
    function showError(message) {
        var box = $('errorBox');
        box.textContent = message;
        box.classList.remove('d-none');
    }

    function clearError() {
        $('errorBox').classList.add('d-none');
    }

    /* ------------------------------------------------------------------
     * 第一步：检测自己是不是真的跑在 WebView2 里面
     * 这一步非常重要 —— 直接双击 index.html 用浏览器打开时，页面看起来
     * 一切正常，但按钮全是哑的。提前告诉你有问题，能省掉几小时排查。
     * ------------------------------------------------------------------ */
    var statusBadge = $('bridgeStatus');
    if (Bridge.isInWebView) {
        statusBadge.className = 'badge text-bg-success';
        statusBadge.textContent = '桥接已连接';
    } else {
        statusBadge.className = 'badge text-bg-danger';
        statusBadge.textContent = '未连接 WebView2';
        $('envWarning').classList.remove('d-none');
    }

    /* ------------------------------------------------------------------
     * ② 请求-响应：让 C# 弹出“选择文件夹”对话框
     * 这是 WebView2 相对纯网页最实用的能力之一。
     * ------------------------------------------------------------------ */
    var btnSelectFolder = $('btnSelectFolder');
    btnSelectFolder.addEventListener('click', async function () {
        clearError();
        btnSelectFolder.disabled = true;   // 防止连点，弹出一堆对话框
        try {
            // await 会一直等到 C# 回包；回包内容就是 C# 方法的返回值。
            // 第三个参数是超时时间（毫秒）。因为这个命令会弹对话框、用户可能想很久，
            // 所以特意给到 2 分钟 —— 默认的 10 秒对“人等对话框”来说太短了。
            var result = await Bridge.call('selectFolder', { title: '请选择一个文件夹' }, 120000);

            if (result && result.path) {
                $('folderPath').textContent = result.path;
            } else {
                $('folderPath').textContent = '（你在 C# 的对话框里点了取消，C# 回传的是空路径）';
            }
        } catch (err) {
            // 超时、C# 报错、命令名写错，都会跑到这里。err.message 里是我写的排查提示。
            showError(err.message);
        } finally {
            btnSelectFolder.disabled = false;
        }
    });

    /* ------------------------------------------------------------------
     * ③ 请求-响应：让 C# 返回一个“复杂对象”
     * C# 返回 Dictionary<string,string>，到这边就是一个普普通通的 JS 对象，
     * 直接用 Object.entries 遍历即可。
     * ------------------------------------------------------------------ */
    var btnSysInfo = $('btnSysInfo');
    btnSysInfo.addEventListener('click', async function () {
        clearError();
        btnSysInfo.disabled = true;
        try {
            var info = await Bridge.call('getSystemInfo');
            var tbody = $('sysInfoBody');
            tbody.innerHTML = '';   // 先清空上一次的表格内容

            Object.keys(info).forEach(function (key) {
                var tr = document.createElement('tr');

                var th = document.createElement('th');
                th.className = 'text-secondary fw-normal';
                th.style.width = '40%';
                th.textContent = key;

                var td = document.createElement('td');
                td.className = 'mono small';
                td.textContent = info[key];

                tr.appendChild(th);
                tr.appendChild(td);
                tbody.appendChild(tr);
            });
        } catch (err) {
            showError(err.message);
        } finally {
            btnSysInfo.disabled = false;
        }
    });

    /* ------------------------------------------------------------------
     * ① 单向消息：只发，不等回复
     * ------------------------------------------------------------------ */
    var pingCount = 0;
    $('btnPing').addEventListener('click', function () {
        clearError();
        Bridge.send('ping', { text: $('pingText').value });

        // send() 没有返回值可等，所以这里没有 await。
        // 想确认 C# 真的收到了？抬头看窗体标题栏。
        pingCount += 1;
        $('pingCount').textContent = pingCount;
    });

    /* ------------------------------------------------------------------
     * ④ 接收 C# 主动推送的消息
     * Bridge.on(类型, 处理函数) —— 类型必须和 C# 那边推送时写的字符串完全一致。
     * ------------------------------------------------------------------ */

    // C# 的定时器每秒推一次
    Bridge.on('clock', function (data) {
        $('clockTime').textContent = data.time;
        $('clockCount').textContent = data.counter;
    });

    // 窗体大小变化时 C# 推一次
    Bridge.on('windowSize', function (data) {
        $('winSize').textContent = data.width + ' × ' + data.height;
    });

    // 页面加载完成后 C# 推的“握手”消息
    Bridge.on('appReady', function (data) {
        $('readyInfo').textContent = 'C# 侧已就绪（版本 ' + data.version + '）：' + data.message;
        // 用 C# 告知的状态初始化开关，避免两边显示不一致
        $('clockSwitch').checked = !!data.clockEnabled;
    });

    // 网页反过来命令 C# 停/开定时器 —— 证明桥是双向的
    var clockSwitch = $('clockSwitch');
    clockSwitch.addEventListener('change', async function () {
        clearError();
        var want = clockSwitch.checked;   // 先记下用户想要的
        try {
            var result = await Bridge.call('setClockEnabled', { enabled: want });
            // 以 C# 回复的状态为准，而不是以界面上的开关为准
            clockSwitch.checked = !!result.enabled;
        } catch (err) {
            showError(err.message);
            clockSwitch.checked = !want;   // 失败就还原开关
        }
    });

    /* ------------------------------------------------------------------
     * ⑤ 消息日志面板
     * Bridge.onTraffic 能拿到所有进出的原始消息，这里把它渲染成可滚动的列表。
     * 排查问题时先看这里，比在两边乱加断点快得多。
     * ------------------------------------------------------------------ */
    var logBox = $('logBox');
    var MAX_LOG_LINES = 60;   // 只留最近 60 条，防止消息多了把内存堆爆

    Bridge.onTraffic(function (direction, envelope) {
        var line = document.createElement('div');
        line.className = 'log-line log-' + direction;

        var head = document.createElement('span');
        head.className = 'log-head';
        var now = new Date().toLocaleTimeString('zh-CN', { hour12: false });
        head.textContent = now + '　' +
            (direction === 'out' ? '→ 发出' : '← 收到') + '　' +
            (envelope && envelope.type ? envelope.type : '(没有 type 字段)');

        var body = document.createElement('pre');
        body.className = 'log-json';
        // 用 textContent 而不是 innerHTML：内容是数据，不是 HTML，避免注入和转义问题
        body.textContent = JSON.stringify(envelope, null, 2);

        line.appendChild(head);
        line.appendChild(body);

        // 最新的放最上面
        logBox.insertBefore(line, logBox.firstChild);

        while (logBox.childElementCount > MAX_LOG_LINES) {
            logBox.removeChild(logBox.lastChild);
        }
    });

    $('btnClearLog').addEventListener('click', function () {
        logBox.innerHTML = '';
    });
})();

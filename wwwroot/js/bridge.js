/* ============================================================================
 * bridge.js —— 网页这一侧的“桥”
 *
 * window.chrome.webview 那套原生 API 用法有点啰嗦（要自己拼 JSON、
 * 自己配对请求和回复），这里把它包装成三个一看就懂的方法：
 *
 *   Bridge.send(类型, 数据)          单向发给 C#，不等回复
 *   Bridge.call(类型, 数据)          发给 C# 并等回复，返回 Promise（可以 await）
 *   Bridge.on(类型, 处理函数)        订阅 C# 主动推过来的消息
 *   Bridge.onTraffic(函数)          偷看所有进出的原始消息（用来做日志面板）
 *
 * 加载顺序：bridge.js 必须在 app.js 前面。
 * ========================================================================== */
(function () {
    'use strict';

    // WebView2 运行时会往网页里注入 window.chrome.webview。
    // 用普通浏览器（或者直接双击 index.html）打开时它是 undefined —— 这正是新手
    // 最常见的“消息发不出去”的原因，所以这里专门记下来，后面给一句人话提示。
    var webview = window.chrome && window.chrome.webview;
    var isInWebView = !!webview;

    var seq = 0;               // 请求编号自增，用来配对“请求”和“回复”
    var pending = new Map();   // id -> { resolve, reject, timer }
    var handlers = new Map();  // 消息类型 -> [处理函数, ...]
    var trafficHooks = [];     // 日志订阅者

    function nextId() {
        seq += 1;
        return 'req-' + seq;
    }

    function emitTraffic(direction, envelope) {
        // direction: 'out' 网页发出 / 'in' 网页收到
        trafficHooks.forEach(function (fn) {
            try {
                fn(direction, envelope);
            } catch (e) {
                console.error('[Bridge] 日志回调出错', e);
            }
        });
    }

    /* ---------------- 收到 C# 发来的消息 ---------------- */
    function handleMessage(event) {
        var msg = event.data;

        // C# 用 PostWebMessageAsJson 发送时，e.data 已经是 JS 对象了；
        // 万一对方用的是 PostWebMessageAsString，e.data 就是字符串 —— 两种都兼容一下。
        if (typeof msg === 'string') {
            try {
                msg = JSON.parse(msg);
            } catch (e) {
                msg = { kind: 'raw', data: msg };
            }
        }
        emitTraffic('in', msg);

        // 情况 1：这是某个 call() 的回复
        if (msg && msg.kind === 'reply' && pending.has(msg.id)) {
            var waiter = pending.get(msg.id);
            pending.delete(msg.id);
            clearTimeout(waiter.timer);
            if (msg.ok) {
                waiter.resolve(msg.data);
            } else {
                waiter.reject(new Error(msg.error || 'C# 侧处理失败'));
            }
            return;
        }

        // 情况 2：这是 C# 主动推来的消息（没有 id，或者 id 已过期）
        var list = handlers.get(msg && msg.type);
        if (list) {
            list.forEach(function (fn) {
                try {
                    fn(msg.data, msg);
                } catch (e) {
                    console.error('[Bridge] 处理 "' + msg.type + '" 时出错', e);
                }
            });
        }
    }

    if (isInWebView) {
        webview.addEventListener('message', handleMessage);
    } else {
        console.warn('[Bridge] 没有检测到 window.chrome.webview，' +
            '现在不是 WebView2 环境。请在 Visual Studio 里按 F5 运行窗体，' +
            '而不是直接双击 index.html。');
    }

    /* ---------------- 单向发送 ---------------- */
    function send(type, payload) {
        if (!isInWebView) {
            console.warn('[Bridge] 不在 WebView2 环境，send("' + type + '") 被忽略');
            return false;
        }
        var msg = { kind: 'request', type: type, payload: payload === undefined ? {} : payload };
        webview.postMessage(msg);   // WebView2 会自己把对象转成 JSON
        emitTraffic('out', msg);
        return true;
    }

    /* ---------------- 请求 + 等回复 ---------------- */
    function call(type, payload, timeoutMs) {
        if (!isInWebView) {
            return Promise.reject(new Error(
                '当前不在 WebView2 环境（window.chrome.webview 不存在），消息发不出去。\n' +
                '请在 Visual Studio 里按 F5 运行窗体，而不是直接双击 index.html。'));
        }

        var id = nextId();
        var msg = { id: id, kind: 'request', type: type, payload: payload === undefined ? {} : payload };

        return new Promise(function (resolve, reject) {
            // 超时保护：万一 C# 侧忘了回、或者命令名写错了，这里能给你一个明确的报错，
            // 而不是让 await 永远卡在那里（这是新手最难查的一类问题）。
            var timer = setTimeout(function () {
                pending.delete(id);
                reject(new Error(
                    '请求超时：C# 侧一直没有回复 type="' + type + '"。可能的原因：\n' +
                    '1) MainForm.RegisterHandlers 里没有注册这个命令名（注意大小写！）\n' +
                    '2) C# 的处理方法里抛了异常，没走进回复逻辑\n' +
                    '3) 这个命令会弹对话框，你需要把超时时间调大一点（第三个参数）'));
            }, timeoutMs || 10000);

            pending.set(id, { resolve: resolve, reject: reject, timer: timer });
            webview.postMessage(msg);
            emitTraffic('out', msg);
        });
    }

    /* ---------------- 订阅 C# 推送 ---------------- */
    function on(type, handler) {
        if (!handlers.has(type)) {
            handlers.set(type, []);
        }
        handlers.get(type).push(handler);
    }

    /* ---------------- 订阅收发日志 ---------------- */
    function onTraffic(fn) {
        trafficHooks.push(fn);
    }

    window.Bridge = {
        isInWebView: isInWebView,
        send: send,
        call: call,
        on: on,
        onTraffic: onTraffic
    };
})();

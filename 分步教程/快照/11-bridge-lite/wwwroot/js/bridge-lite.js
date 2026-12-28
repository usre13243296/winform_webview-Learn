// ============================================================================
// bridge-lite.js —— 网页这一侧的"桥"（教学版）
//
// 把 window.chrome.webview 那套啰嗦的写法，包装成三个一看就懂的方法：
//
//   Bridge.send(类型, 数据)             单向通知 C#，不等回复
//   Bridge.call(类型, 数据, 超时毫秒)    向 C# 提问并等回答，返回 Promise（用 await 取结果）
//   Bridge.on(类型, 处理函数)            订阅 C# 主动推来的消息
//
// 这个文件要在页面自己的脚本之前加载（因为页面要用到 Bridge）。
// ============================================================================

// 这段代码只有在 WinForms 程序里打开页面时才有意义
if (!window.chrome || !window.chrome.webview) {
    throw new Error('这个页面必须在 WinForms 程序里打开。直接用浏览器打开时，没法和 C# 通信。');
}

var webview = window.chrome.webview;

var seq = 0;               // 提问次数，用来生成号牌
var pending = {};          // 登记本：号牌 -> 还在等这个回答的人
var handlers = {};         // 订阅表：消息类型 -> [处理函数, ...]

/* ---------------- 收：C# 发来的消息都先到这里 ---------------- */
webview.addEventListener('message', function (event) {
    var msg = event.data;

    // 情况 1：这是某个提问的回答（带着 id，而且这个 id 在登记本里）
    if (msg.id && pending[msg.id]) {
        var waiter = pending[msg.id];
        delete pending[msg.id];
        clearTimeout(waiter.timer);

        if (msg.ok) {
            waiter.resolve(msg.data);                                // 成功
        } else {
            waiter.reject(new Error(msg.error || 'C# 侧处理失败'));   // 失败
        }
        return;
    }

    // 情况 2：这是 C# 主动推来的消息，形状是 { type: "xxx", data: {...} }
    var list = handlers[msg.type];
    if (list) {
        list.forEach(function (fn) {
            try {
                fn(msg.data, msg);       // 把 data 交给订阅了这个类型的处理函数
            } catch (e) {
                // 一个处理函数出错，不能连累其他处理函数
                console.error('[Bridge] 处理 "' + msg.type + '" 时出错', e);
            }
        });
    }
});

/* ---------------- 单向通知 ---------------- */
function send(type, payload) {
    if (payload === undefined) {
        payload = {};
    }

    webview.postMessage({ type: type, payload: payload });
}

/* ---------------- 提问 + 等回答 ---------------- */
function call(type, payload, timeoutMs) {
    var id = 'req-' + (++seq);          // 拿一张号牌

    if (payload === undefined) {
        payload = {};
    }

    return new Promise(function (resolve, reject) {

        // 安全网：超过时限还没有回答，就主动放弃并报错
        var timer = setTimeout(function () {
            delete pending[id];
            reject(new Error(
                '请求超时：C# 一直没有回复 type="' + type + '"。可能的原因：\n' +
                '1) C# 那边没有这个命令名（注意大小写）\n' +
                '2) C# 处理时出错了，而且没有把错误回给网页'));
        }, timeoutMs || 10000);         // 没指定时限时，默认 10 秒

        pending[id] = { resolve: resolve, reject: reject, timer: timer };

        webview.postMessage({ id: id, type: type, payload: payload });
    });
}

/* ---------------- 订阅 C# 的推送 ---------------- */
function on(type, handler) {
    if (!handlers[type]) {
        handlers[type] = [];            // 这种类型第一次被订阅：先建一个空列表
    }

    handlers[type].push(handler);
}

// 把这三个方法交给页面使用
var Bridge = { send: send, call: call, on: on };

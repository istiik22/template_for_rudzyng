mergeInto(LibraryManager.library, {
    SendToBrowser: function(messagePtr) {
        var message = UTF8ToString(messagePtr);
        console.log("Unity -> Browser:", message);
        
        try {
            var data = JSON.parse(message);
            
            if (data.method) {
                // Это HTTP запрос
                var xhr = new XMLHttpRequest();
                xhr.open(data.method, data.url, true);
                
                // Устанавливаем заголовки
                if (data.headers) {
                    var headers = JSON.parse(data.headers);
                    for (var key in headers) {
                        xhr.setRequestHeader(key, headers[key]);
                    }
                }
                
                xhr.onreadystatechange = function() {
                    if (xhr.readyState === 4) {
                        var response = {
                            requestId: data.requestId,
                            data: JSON.stringify({
                                status: xhr.status,
                                response: xhr.responseText,
                                error: xhr.status !== 200 ? xhr.statusText : null
                            })
                        };
                        window.SendToBrowserResponse(JSON.stringify(response));
                    }
                };
                
                xhr.send(data.body || null);
            }
        } catch(e) {
            console.error("SendToBrowser error:", e);
        }
    },
    
    GetFromBrowser: function() {
        if (window.GetFromBrowserResponse) {
            var pending = window.GetFromBrowserResponse();
            if (pending) {
                var buffer = _malloc(pending.length + 1);
                for (var i = 0; i < pending.length; i++) {
                    setValue(buffer + i, pending.charCodeAt(i), 'i8');
                }
                setValue(buffer + pending.length, 0, 'i8');
                return buffer;
            }
        }
        return 0;
    }
});
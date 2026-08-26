(function () {
  'use strict';

  var roomId = document.getElementById('chatRoomId')?.value;
  if (!roomId || typeof signalR === 'undefined') return;

  var connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/chat')
    .withAutomaticReconnect()
    .build();

  var log = document.getElementById('chatLog');
  var input = document.getElementById('chatInput');
  var form = document.getElementById('chatForm');
  var typingEl = document.getElementById('chatTyping');
  var typingTimer;

  function appendMessage(msg) {
    if (!log) return;
    var mine = msg.senderId === document.getElementById('chatUserId')?.value;
    var bubble = document.createElement('div');
    bubble.className = 'lw-chat-bubble' + (mine ? ' is-mine' : '');
    bubble.innerHTML = '<strong>' + (msg.senderName || '') + '</strong><div>' + (msg.content || '') + '</div>';
    log.appendChild(bubble);
    log.scrollTop = log.scrollHeight;
  }

  connection.on('ReceiveMessage', appendMessage);
  connection.on('UserTyping', function (name, isTyping) {
    if (!typingEl) return;
    typingEl.textContent = isTyping ? (name + ' is typing…') : '';
  });
  connection.on('Error', function (message) {
    if (window.lwToast) window.lwToast(message);
  });

  connection.start().then(function () {
    return connection.invoke('JoinRoom', roomId);
  }).then(function () {
    return connection.invoke('MarkRead', roomId);
  }).catch(function (err) {
    console.error(err);
  });

  if (form && input) {
    form.addEventListener('submit', function (e) {
      e.preventDefault();
      var text = input.value.trim();
      if (!text) return;
      connection.invoke('SendMessage', roomId, text).then(function () {
        input.value = '';
      });
    });

    input.addEventListener('input', function () {
      connection.invoke('Typing', roomId, true);
      clearTimeout(typingTimer);
      typingTimer = setTimeout(function () {
        connection.invoke('Typing', roomId, false);
      }, 800);
    });
  }
})();

---
title: Voice chat
sidebar_label: Voice chat
sidebar_position: 7
description: Players talk with each other in named voice channels, wherever they are on the game server.
---

With the plugin **Voice chat**, players talk with each other in voice channels.
A player joins a channel by its name; everybody in the channel hears everybody
else, no matter on which map or where on it they are. The game client sends the
audio over its normal game connection, so no further port has to be opened.

The plugin is deactivated by default. Then a client which asks to join a channel
is told that the voice chat isn't available.

## Channels

* A channel exists while somebody is in it. The first player who joins a name
  creates the channel; when the last member leaves, it's gone.
* Names are compared without regard to case: *Lobby* and *lobby* are the same
  channel. They consist of letters, digits, spaces, hyphens and underscores, and
  are at most 20 bytes long.
* A player is in at most one channel. Joining another channel leaves the
  previous one. Going back to the character selection or disconnecting leaves
  the channel, too.
* Whenever somebody joins or leaves, all members get the new member list, so the
  client can show who is in the channel and who is speaking.

A channel belongs to one game server: players on different game servers can't
hear each other, even in channels with the same name.

Channels are never stored in the database; they only exist in the memory of
the game server. When the last member leaves a channel, goes back to the
character selection, closes the game or loses the connection, the channel is
removed. After a restart of the server, there are no channels.

## Administration

While the plugin is active, the admin panel shows the menu entry **Voice**. The
page lists the voice channels of all game servers with their members, and
refreshes itself every few seconds. An operator can:

* **Close channel**: removes all members of the channel, and with them the
  channel.
* **Close all channels**: does that for every channel of every game server.
* **Remove from channel**: removes one player from a channel. When it was the
  last member, the channel is gone.

A removed player's client is told that it left the channel, like when the
player leaves it himself, and the player may join again. Every action is
recorded in the audit history.

The page needs the game servers in the same process as the admin panel, as in
the all-in-one deployment; in a distributed deployment the menu entry isn't
shown.

## Clients

Only the open source client ([MuMain](https://github.com/sven-n/MuMain)) supports
the voice chat. It records the voice while the player holds the push-to-talk
key, encodes it with Opus and sends it to the server, which relays it unchanged
to the other members of the channel. The server doesn't decode or record the
audio.

## Settings

The plugin is configured on the [Plugins](../admin-panel/plugins.md) page:

| Setting | Default | Meaning |
|---|---|---|
| Maximum members per channel | 20 | The maximum number of players in one channel, at most 255. The audio of every speaker is sent to all other members, so the traffic of a channel grows quickly with its members. |
| Minimum channel name length | 3 | The minimum number of characters of a channel name. |
| Maximum message size | 600 | The maximum number of bytes of audio in one message. Bigger messages are dropped. |
| Maximum bytes per second | 8000 | The maximum amount of audio one speaker may send per second. What's above is dropped. 8000 bytes are 64 kbit/s; the client usually needs about 3000. |

## Traffic

The client sends about 3 kB of audio per second while the player speaks, and
nothing while he's silent. The server sends the audio of each speaker to every
other member of the channel: with five members of which one speaks, that's about
12 kB per second of outgoing traffic.

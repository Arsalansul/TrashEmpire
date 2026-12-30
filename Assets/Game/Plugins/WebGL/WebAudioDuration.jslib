// Unity 6000.3 queries the length of M4A clips synchronously, before
// decodeAudioData has fulfilled its promise. Read the movie duration while
// the original ArrayBuffer is still attached, then prefer the decoded length.
(function (library) {
  var key = '$jsAudioCreateUncompressedSoundClipFromCompressedAudio';
  if (typeof library[key] !== 'function')
    throw new Error('Unity Web Audio clip factory changed. Review WebAudioDuration.jslib.');

  library.$teDecodeClip = library[key];
  library.$teDecodeClip__deps = library[key + '__deps'];
  library.$teMovieSamples = function (data, rate) {
    var view = new DataView(data);
    var pos = 0, end = view.byteLength;
    // Top-level MP4 boxes, then direct children of moov. Skip mdat in O(1).
    var inMovie = false;
    while (pos + 8 <= end) {
      var size = view.getUint32(pos), type = view.getUint32(pos + 4);
      if (size < 8 || size > end - pos) return 0;
      if (!inMovie && type === 0x6d6f6f76) { // moov
        end = pos + size;
        pos += 8;
        inMovie = true;
        continue;
      }
      if (inMovie && type === 0x6d766864 && size >= 28) { // mvhd
        var version = view.getUint8(pos + 8);
        if (version > 1 || (version === 1 && size < 40)) return 0;
        var scale = view.getUint32(pos + (version ? 28 : 20));
        if (!scale || (version && view.getUint32(pos + 32))) return 0;
        var duration = view.getUint32(pos + (version ? 36 : 24));
        var samples = Math.round(duration * rate / scale);
        return duration !== 0xffffffff && samples <= 0x7fffffff ? samples : 0;
      }
      pos += size;
    }
    return 0;
  };
  library[key + '__deps'] = ['$teDecodeClip', '$teMovieSamples', '$WEBAudio'];
  library[key] = function (data) {
    var samples = teMovieSamples(data, WEBAudio.audioContext.sampleRate);
    var clip = teDecodeClip(data);
    if (samples) {
      var decodedLength = clip.getLength;
      clip.getLength = function () {
        if (this.buffer) return decodedLength.call(this);
        return this.error ? 0 : samples;
      };
    }
    return clip;
  };
})(LibraryManager.library);

mergeInto(LibraryManager.library, {
  TE_YandexLanguage__deps: ['$stringToNewUTF8'],
  TE_YandexLanguage: function () {
    var language = window.trashEmpireLanguage;
    return language ? stringToNewUTF8(language) : 0;
  },

  TE_YandexInit: function (paymentsEnabled) {
    var existing = Module['trashYandex'];
    if (existing && existing.sdk) {
      existing.emit('initialized');
      if (existing.reload) existing.reload();
      return;
    }
    var state = Module['trashYandex'] = { events: [], sdk: null, payments: null };
    function emit(type, data) {
      state.events.push(JSON.stringify(Object.assign({type: type}, data || {})));
    }
    state.emit = emit;
    state.receipt = function (type, purchase, request) {
      emit(type, {product: purchase.productID, token: purchase.purchaseToken, request: request});
    };
    Promise.resolve().then(function () {
      return window.trashEmpireInit;
    }).then(function (sdk) {
      if (!sdk) throw new Error('Yandex SDK unavailable');
      state.sdk = sdk;
      sdk.on('game_api_pause', function () { emit('pause'); });
      sdk.on('game_api_resume', function () { emit('resume'); });
      emit('initialized');
      if (!paymentsEnabled) return;
      state.reload = function () {
        return sdk.getPayments().then(function (payments) {
        state.payments = payments;
        return payments.getPurchases().then(function (owned) {
          owned.forEach(function (purchase) { state.receipt('owned', purchase, 0); });
          return payments.getCatalog();
        }).then(function (products) {
          products.forEach(function (item) { emit('price', {product: item.id, price: item.price}); });
          emit('catalog');
        });
      }).catch(function () {
        console.warn('Yandex Games: payments unavailable');
        emit('unavailable');
        });
      };
      return state.reload();
    }).catch(function () {
      console.warn('Yandex Games: SDK unavailable');
      emit('unavailable');
    });
  },

  TE_YandexNext__deps: ['$stringToNewUTF8'],
  TE_YandexNext: function () {
    var state = Module['trashYandex'];
    return state && state.events.length ? stringToNewUTF8(state.events.shift()) : 0;
  },

  TE_YandexCall: function (commandPtr, argumentPtr, request) {
    var command = UTF8ToString(commandPtr);
    var arg = UTF8ToString(argumentPtr);
    var state = Module['trashYandex'];
    var sdk = state.sdk;
    if (command === 'ready') {
      if (sdk.features && sdk.features.LoadingAPI) sdk.features.LoadingAPI.ready();
      return;
    }
    if (command === 'consume') {
      // Do not consume if the grant and token have not reached IndexedDB.
      state.sync = (state.sync || Promise.resolve()).then(function () {
        return new Promise(function (resolve, reject) {
          var file = '/idbfs/arsalansul-trash-empire/city-v1.json';
          var snapshot = JSON.parse(FS.readFile(file, {encoding: 'utf8'}));
          if (snapshot.workshop.purchaseTokens.indexOf('yandex/' + arg) < 0) {
            reject(); return;
          }
          FS.syncfs(false, function (error) { if (error) reject(error); else resolve(); });
        });
      }).then(function () {
        return state.payments.consumePurchase(arg);
      }).catch(function () { console.warn('Yandex Games: purchase pending next launch'); });
      return;
    }
    if (command === 'buy') {
      Promise.resolve().then(function () {
        return state.payments.purchase({id: arg});
      }).then(function (purchase) {
        state.receipt('bought', purchase, request);
      }).catch(function (error) {
        var cancelled = error && (error.code === 'USER_CANCELLED' || error.code === 'PURCHASE_CANCELED');
        state.emit(cancelled ? 'cancelled' : 'failed', {request: request});
      });
      return;
    }
    var finished = false, rewarded = false;
    function finish(result) {
      if (finished) return;
      finished = true;
      state.emit('ad', {request: request, result: result});
    }
    var callbacks = {
      onClose: function (shown) {
        finish(rewarded ? 'rewarded' : shown === false ? 'unavailable' : 'closed');
      },
      onError: function () { finish('failed'); },
      onOffline: function () { finish('unavailable'); }
    };
    try {
      if (command === 'video') {
        callbacks.onRewarded = function () { rewarded = true; };
        sdk.adv.showRewardedVideo({callbacks: callbacks});
      } else if (command === 'interstitial') {
        sdk.adv.showFullscreenAdv({callbacks: callbacks});
      }
    } catch (error) { finish('failed'); }
  }
});

// Items both sides can offer.
function tradeOffer(instance, title, amount, price) {
    return { instance = instance, title = title, amount = amount, price = price };
}

function tradeGoods(message) {
    local offers = [];
    foreach (i, instance in message.goods) {
        offers.append(tradeOffer(
            instance,
            message.goodsTitles[i],
            message.goodsAmounts[i],
            message.goodsPrices[i]
        ));
    }

    return offers;
}

function tradeWanted(message) {
    local wanted = {};
    foreach (i, instance in message.wanted) {
        wanted[instance.toupper()] <- { amount = message.wantedAmounts[i], price = message.wantedPrices[i] };
    }

    local offers = [];
    foreach (entry in playerItemEntries()) {
        local key = entry.instance.toupper();
        if (!entry.equipped && key in wanted) {
            local amount = uiMin(entry.amount, wanted[key].amount);
            offers.append(tradeOffer(entry.instance, entry.title, amount, wanted[key].price));
        }
    }

    return offers;
}

function tradeSignature(offers) {
    local text = "";
    foreach (offer in offers) {
        text += offer.instance + ":" + offer.amount + ":" + offer.price + ";";
    }

    return text;
}

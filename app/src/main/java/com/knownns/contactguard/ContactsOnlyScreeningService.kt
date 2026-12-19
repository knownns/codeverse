package com.knownns.contactguard

import android.Manifest
import android.content.pm.PackageManager
import android.net.Uri
import android.provider.ContactsContract
import android.telecom.Call
import android.telecom.CallScreeningService
import android.telecom.TelecomManager
import android.util.Log

/**
 * Called by the system for every incoming call once this app holds the call-screening role.
 * Calls from numbers saved in contacts ring normally; everything else is rejected silently.
 */
class ContactsOnlyScreeningService : CallScreeningService() {

    override fun onScreenCall(details: Call.Details) {
        if (details.callDirection != Call.Details.DIRECTION_INCOMING) {
            respondToCall(details, CallResponse.Builder().build())
            return
        }

        val store = GuardStore(this)
        val settings = store.settings
        val decision = try {
            val rawNumber = details.handle?.schemeSpecificPart
            val number = CallDecider.normalize(rawNumber)
            val hidden = details.handlePresentation != TelecomManager.PRESENTATION_ALLOWED
            val contactsReadable = checkSelfPermission(Manifest.permission.READ_CONTACTS) ==
                PackageManager.PERMISSION_GRANTED
            val isContact = contactsReadable && !rawNumber.isNullOrBlank() && isInContacts(rawNumber)

            CallDecider.decide(
                call = IncomingCall(
                    number = number,
                    isHidden = hidden,
                    isContact = isContact,
                    contactsReadable = contactsReadable,
                    nowMillis = System.currentTimeMillis(),
                ),
                settings = settings,
                lastBlockedAtForNumber = store.lastBlockedAt(number),
            ).also {
                if (it is Decision.Block) {
                    store.recordBlocked(BlockedCall(number, System.currentTimeMillis(), it.reason))
                }
            }
        } catch (e: Exception) {
            // Never block on an unexpected error: a missed spam call is better than a missed contact.
            Log.e(TAG, "Screening failed, letting the call through", e)
            Decision.Allow
        }

        val response = when (decision) {
            Decision.Allow -> CallResponse.Builder().build()
            is Decision.Block -> CallResponse.Builder()
                .setDisallowCall(true)
                .setRejectCall(true)
                .setSkipNotification(true)
                .setSkipCallLog(!settings.keepInCallLog)
                .build()
        }
        respondToCall(details, response)
    }

    private fun isInContacts(number: String): Boolean {
        val uri = Uri.withAppendedPath(
            ContactsContract.PhoneLookup.CONTENT_FILTER_URI,
            Uri.encode(number),
        )
        contentResolver.query(uri, arrayOf(ContactsContract.PhoneLookup._ID), null, null, null)
            ?.use { return it.moveToFirst() }
        return false
    }

    private companion object {
        const val TAG = "ContactGuard"
    }
}

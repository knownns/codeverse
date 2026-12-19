package com.knownns.contactguard

/** Why an incoming call was rejected. */
enum class BlockReason { UNKNOWN_NUMBER, HIDDEN_NUMBER }

sealed interface Decision {
    data object Allow : Decision
    data class Block(val reason: BlockReason) : Decision
}

/** Everything the decision needs, gathered by the screening service. */
data class IncomingCall(
    val number: String?,
    val isHidden: Boolean,
    val isContact: Boolean,
    val contactsReadable: Boolean,
    val nowMillis: Long,
)

data class GuardSettings(
    val enabled: Boolean = true,
    val blockHidden: Boolean = true,
    val allowRepeatCaller: Boolean = false,
    val keepInCallLog: Boolean = true,
)

/**
 * Pure decision logic, kept free of Android types so it can be unit tested.
 *
 * Rules, in order:
 *  1. Protection off -> allow.
 *  2. Hidden / empty number -> block if [GuardSettings.blockHidden], otherwise allow.
 *  3. Contacts cannot be read (permission revoked) -> allow, so nobody gets cut off by mistake.
 *  4. Number is in contacts -> allow.
 *  5. Same number was already blocked within [REPEAT_WINDOW_MILLIS] and repeat calls are
 *     allowed -> allow (an urgent caller trying again gets through).
 *  6. Otherwise -> block.
 */
object CallDecider {
    const val REPEAT_WINDOW_MILLIS = 3 * 60 * 1000L

    fun decide(
        call: IncomingCall,
        settings: GuardSettings,
        lastBlockedAtForNumber: Long?,
    ): Decision {
        if (!settings.enabled) return Decision.Allow

        if (call.isHidden || call.number.isNullOrBlank()) {
            return if (settings.blockHidden) Decision.Block(BlockReason.HIDDEN_NUMBER) else Decision.Allow
        }

        if (!call.contactsReadable) return Decision.Allow
        if (call.isContact) return Decision.Allow

        if (settings.allowRepeatCaller && lastBlockedAtForNumber != null &&
            call.nowMillis - lastBlockedAtForNumber in 0..REPEAT_WINDOW_MILLIS
        ) {
            return Decision.Allow
        }

        return Decision.Block(BlockReason.UNKNOWN_NUMBER)
    }

    /** Keeps digits and a leading '+', so "+994 (50) 123-45-67" and "+994501234567" match. */
    fun normalize(number: String?): String? {
        if (number.isNullOrBlank()) return null
        val trimmed = number.trim()
        val digits = trimmed.filter { it.isDigit() }
        if (digits.isEmpty()) return null
        return if (trimmed.startsWith("+")) "+$digits" else digits
    }
}

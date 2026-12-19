package com.knownns.contactguard

import org.junit.Assert.assertEquals
import org.junit.Test

class CallDeciderTest {

    private val now = 1_000_000_000L

    private fun call(
        number: String? = "+994501234567",
        hidden: Boolean = false,
        contact: Boolean = false,
        readable: Boolean = true,
    ) = IncomingCall(number, hidden, contact, readable, now)

    @Test
    fun contactIsAllowed() {
        assertEquals(Decision.Allow, CallDecider.decide(call(contact = true), GuardSettings(), null))
    }

    @Test
    fun unknownNumberIsBlocked() {
        assertEquals(
            Decision.Block(BlockReason.UNKNOWN_NUMBER),
            CallDecider.decide(call(), GuardSettings(), null),
        )
    }

    @Test
    fun disabledAllowsEverything() {
        assertEquals(Decision.Allow, CallDecider.decide(call(), GuardSettings(enabled = false), null))
    }

    @Test
    fun hiddenNumberFollowsSetting() {
        assertEquals(
            Decision.Block(BlockReason.HIDDEN_NUMBER),
            CallDecider.decide(call(number = null, hidden = true), GuardSettings(), null),
        )
        assertEquals(
            Decision.Allow,
            CallDecider.decide(call(number = null, hidden = true), GuardSettings(blockHidden = false), null),
        )
    }

    @Test
    fun unreadableContactsFailOpen() {
        assertEquals(Decision.Allow, CallDecider.decide(call(readable = false), GuardSettings(), null))
    }

    @Test
    fun repeatCallerAllowedOnlyWhenEnabledAndWithinWindow() {
        val recent = now - 60_000L
        val old = now - CallDecider.REPEAT_WINDOW_MILLIS - 1
        val repeatOn = GuardSettings(allowRepeatCaller = true)

        assertEquals(Decision.Allow, CallDecider.decide(call(), repeatOn, recent))
        assertEquals(Decision.Block(BlockReason.UNKNOWN_NUMBER), CallDecider.decide(call(), repeatOn, old))
        assertEquals(Decision.Block(BlockReason.UNKNOWN_NUMBER), CallDecider.decide(call(), GuardSettings(), recent))
    }

    @Test
    fun normalizeKeepsDigitsAndPlus() {
        assertEquals("+994501234567", CallDecider.normalize(" +994 (50) 123-45-67 "))
        assertEquals("0501234567", CallDecider.normalize("050 123 45 67"))
        assertEquals(null, CallDecider.normalize(""))
        assertEquals(null, CallDecider.normalize("anonymous"))
    }
}

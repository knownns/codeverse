package com.knownns.contactguard

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import com.knownns.contactguard.ui.ContactGuardTheme
import com.knownns.contactguard.ui.MainScreen

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            ContactGuardTheme {
                MainScreen(store = GuardStore(this))
            }
        }
    }
}

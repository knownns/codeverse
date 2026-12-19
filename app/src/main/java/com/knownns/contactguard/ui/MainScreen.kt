package com.knownns.contactguard.ui

import android.Manifest
import android.app.role.RoleManager
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.provider.ContactsContract
import android.provider.Settings
import android.text.format.DateUtils
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.core.content.ContextCompat
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LifecycleEventEffect
import com.knownns.contactguard.BlockReason
import com.knownns.contactguard.BlockedCall
import com.knownns.contactguard.GuardSettings
import com.knownns.contactguard.GuardStore
import com.knownns.contactguard.R

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun MainScreen(store: GuardStore) {
    val context = LocalContext.current
    var roleHeld by remember { mutableStateOf(isScreeningRoleHeld(context)) }
    var contactsGranted by remember { mutableStateOf(hasContactsPermission(context)) }
    var settings by remember { mutableStateOf(store.settings) }
    var history by remember { mutableStateOf(store.blockedCalls()) }

    LifecycleEventEffect(Lifecycle.Event.ON_RESUME) {
        roleHeld = isScreeningRoleHeld(context)
        contactsGranted = hasContactsPermission(context)
        history = store.blockedCalls()
    }

    val roleLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.StartActivityForResult()
    ) { roleHeld = isScreeningRoleHeld(context) }

    val contactsLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { granted -> contactsGranted = granted }

    fun update(newSettings: GuardSettings) {
        settings = newSettings
        store.settings = newSettings
    }

    Scaffold(
        topBar = { TopAppBar(title = { Text(stringResource(R.string.app_name)) }) }
    ) { padding ->
        LazyColumn(
            modifier = Modifier
                .fillMaxSize()
                .padding(padding),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            item {
                StatusCard(
                    active = roleHeld && contactsGranted && settings.enabled,
                    roleHeld = roleHeld,
                    contactsGranted = contactsGranted,
                    onRequestRole = {
                        val roleManager = context.getSystemService(RoleManager::class.java)
                        roleLauncher.launch(
                            roleManager.createRequestRoleIntent(RoleManager.ROLE_CALL_SCREENING)
                        )
                    },
                    onRequestContacts = {
                        contactsLauncher.launch(Manifest.permission.READ_CONTACTS)
                    },
                    onOpenAppSettings = {
                        context.startActivity(
                            Intent(
                                Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                                Uri.fromParts("package", context.packageName, null),
                            )
                        )
                    },
                )
            }

            item {
                Card(modifier = Modifier.padding(horizontal = 16.dp)) {
                    SettingRow(
                        title = stringResource(R.string.setting_enabled),
                        summary = stringResource(R.string.setting_enabled_summary),
                        checked = settings.enabled,
                        onChange = { update(settings.copy(enabled = it)) },
                    )
                    HorizontalDivider()
                    SettingRow(
                        title = stringResource(R.string.setting_block_hidden),
                        summary = stringResource(R.string.setting_block_hidden_summary),
                        checked = settings.blockHidden,
                        onChange = { update(settings.copy(blockHidden = it)) },
                    )
                    HorizontalDivider()
                    SettingRow(
                        title = stringResource(R.string.setting_repeat),
                        summary = stringResource(R.string.setting_repeat_summary),
                        checked = settings.allowRepeatCaller,
                        onChange = { update(settings.copy(allowRepeatCaller = it)) },
                    )
                    HorizontalDivider()
                    SettingRow(
                        title = stringResource(R.string.setting_call_log),
                        summary = stringResource(R.string.setting_call_log_summary),
                        checked = settings.keepInCallLog,
                        onChange = { update(settings.copy(keepInCallLog = it)) },
                    )
                }
            }

            item {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(start = 16.dp, end = 8.dp, top = 8.dp),
                    verticalAlignment = Alignment.CenterVertically,
                ) {
                    Text(
                        text = stringResource(R.string.history_title, history.size),
                        style = MaterialTheme.typography.titleMedium,
                        modifier = Modifier.weight(1f),
                    )
                    if (history.isNotEmpty()) {
                        TextButton(onClick = {
                            store.clearHistory()
                            history = emptyList()
                        }) { Text(stringResource(R.string.history_clear)) }
                    }
                }
            }

            if (history.isEmpty()) {
                item {
                    Text(
                        text = stringResource(R.string.history_empty),
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                        modifier = Modifier.padding(horizontal = 16.dp),
                    )
                }
            } else {
                items(history, key = { "${it.timeMillis}-${it.number}" }) { call ->
                    BlockedCallRow(call = call, onAddContact = { addToContacts(context, it) })
                }
            }

            item { Spacer(Modifier.padding(bottom = 24.dp)) }
        }
    }
}

@Composable
private fun StatusCard(
    active: Boolean,
    roleHeld: Boolean,
    contactsGranted: Boolean,
    onRequestRole: () -> Unit,
    onRequestContacts: () -> Unit,
    onOpenAppSettings: () -> Unit,
) {
    val colors = if (active) {
        CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.primaryContainer)
    } else {
        CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.errorContainer)
    }
    Card(
        colors = colors,
        modifier = Modifier
            .fillMaxWidth()
            .padding(horizontal = 16.dp),
    ) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text(
                text = stringResource(if (active) R.string.status_active else R.string.status_inactive),
                style = MaterialTheme.typography.titleLarge,
                fontWeight = FontWeight.SemiBold,
            )
            Text(
                text = stringResource(
                    if (active) R.string.status_active_summary else R.string.status_inactive_summary
                ),
                style = MaterialTheme.typography.bodyMedium,
            )
            if (!roleHeld) {
                Button(onClick = onRequestRole, modifier = Modifier.fillMaxWidth()) {
                    Text(stringResource(R.string.action_grant_role))
                }
            }
            if (!contactsGranted) {
                Button(onClick = onRequestContacts, modifier = Modifier.fillMaxWidth()) {
                    Text(stringResource(R.string.action_grant_contacts))
                }
                TextButton(onClick = onOpenAppSettings) {
                    Text(stringResource(R.string.action_open_settings))
                }
            }
        }
    }
}

@Composable
private fun SettingRow(
    title: String,
    summary: String,
    checked: Boolean,
    onChange: (Boolean) -> Unit,
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Column(Modifier.weight(1f)) {
            Text(title, style = MaterialTheme.typography.bodyLarge)
            Text(
                summary,
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
        }
        Spacer(Modifier.width(12.dp))
        Switch(checked = checked, onCheckedChange = onChange)
    }
}

@Composable
private fun BlockedCallRow(call: BlockedCall, onAddContact: (String) -> Unit) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .padding(start = 16.dp, end = 8.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Column(Modifier.weight(1f)) {
            Text(
                text = call.number ?: stringResource(R.string.hidden_number),
                style = MaterialTheme.typography.bodyLarge,
            )
            val reason = stringResource(
                if (call.reason == BlockReason.HIDDEN_NUMBER) R.string.reason_hidden else R.string.reason_unknown
            )
            val time = DateUtils.getRelativeTimeSpanString(
                call.timeMillis,
                System.currentTimeMillis(),
                DateUtils.MINUTE_IN_MILLIS,
            )
            Text(
                text = "$time · $reason",
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
        }
        call.number?.let { number ->
            TextButton(onClick = { onAddContact(number) }) {
                Text(stringResource(R.string.action_add_contact))
            }
        }
    }
}

private fun isScreeningRoleHeld(context: Context): Boolean {
    val roleManager = context.getSystemService(RoleManager::class.java) ?: return false
    return roleManager.isRoleAvailable(RoleManager.ROLE_CALL_SCREENING) &&
        roleManager.isRoleHeld(RoleManager.ROLE_CALL_SCREENING)
}

private fun hasContactsPermission(context: Context): Boolean =
    ContextCompat.checkSelfPermission(context, Manifest.permission.READ_CONTACTS) ==
        PackageManager.PERMISSION_GRANTED

private fun addToContacts(context: Context, number: String) {
    val intent = Intent(Intent.ACTION_INSERT).apply {
        type = ContactsContract.RawContacts.CONTENT_TYPE
        putExtra(ContactsContract.Intents.Insert.PHONE, number)
    }
    runCatching { context.startActivity(intent) }
}

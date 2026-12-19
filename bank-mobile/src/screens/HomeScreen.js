import { useEffect, useState } from 'react';
import { ScrollView, Text, TextInput, View } from 'react-native';
import { getAccount } from '../api';
import { Button, Header } from '../components';
import { styles } from '../styles';

// The logged-in user's account and the button to scan a QR code.
export default function HomeScreen({ token, ownerName, onScan, onQrText, onLogout }) {
  const [account, setAccount] = useState(null);
  const [error, setError] = useState('');
  const [qrText, setQrText] = useState('');

  useEffect(() => {
    getAccount(token).then(setAccount).catch((e) => setError(e.message));
  }, [token]);

  return (
    <View style={styles.screen}>
      <Header title="Bank" />
      <ScrollView contentContainerStyle={styles.content}>
        <View style={styles.card}>
          <Text style={styles.title}>{ownerName}</Text>
          {error ? <Text style={styles.error}>{error}</Text> : null}
          {account && (
            <>
              <Text style={styles.label}>Account</Text>
              <Text style={styles.value}>{account.accountNumber}</Text>
              <Text style={styles.label}>Available</Text>
              <Text style={styles.amount}>{account.available.toFixed(2)} {account.currency}</Text>
            </>
          )}
          <Button title="Scan QR code" onPress={onScan} />
        </View>

        {/* Without a camera (e.g. in the browser) the text of the QR code can be pasted. */}
        <View style={styles.card}>
          <Text style={styles.muted}>No camera? Paste the QR code text:</Text>
          <TextInput style={styles.input} value={qrText} onChangeText={setQrText} autoCapitalize="none" autoCorrect={false} multiline />
          <Button title="Continue" onPress={() => onQrText(qrText.trim())} disabled={!qrText.trim()} secondary />
        </View>

        <Button title="Log out" onPress={onLogout} secondary />
      </ScrollView>
    </View>
  );
}
